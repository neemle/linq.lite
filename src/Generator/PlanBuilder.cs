using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace LinqLite.Generator;

internal static class PlanBuilder
{
    public static ChainPlan? Build(SemanticModel model, ChainWalk walk, CancellationToken cancellationToken) =>
        Attempt(model, walk, cancellationToken).Plan;

    public static PlanAttempt Attempt(SemanticModel model, ChainWalk walk, CancellationToken cancellationToken)
    {
        if (!walk.IsWhole || (walk.IsContinued && TerminalNames.TryGet(LinkName.Of(walk.Links[^1]), out _)))
        {
            return PlanAttempt.Refuse(RefusalReason.ChainShapeNotSupported, string.Empty);
        }

        if (PlanRoot.Of(model.GetTypeInfo(walk.Root, cancellationToken).Type, model.Compilation) is not { } root)
        {
            return PlanAttempt.Refuse(RefusalReason.RootTypeNotSupported, string.Empty);
        }

        var types = new List<ITypeSymbol> { root.Element };
        var stages = ImmutableArray.CreateBuilder<Stage>();
        var element = TypeFormat.Text(root.Element);
        for (var index = 0; index < walk.Links.Length - 1; index++)
        {
            var name = LinkName.Of(walk.Links[index]);
            var call = LinqCall.Bind(model.GetSymbolInfo(walk.Links[index], cancellationToken).Symbol as IMethodSymbol);
            if (call?.Operator is not { } op)
            {
                return PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, name);
            }

            if (LinkLocation.Of(model, walk.Links[index], cancellationToken) is not { } location)
            {
                return PlanAttempt.Refuse(RefusalReason.LocationNotInterceptable, name);
            }

            var input = call.Method.TypeArguments[0];
            var result = op == OperatorKind.Where ? input : call.Method.TypeArguments[1];
            if (TypeFormat.Text(input) != element)
            {
                return PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, name);
            }

            types.Add(call.Method.Parameters[0].Type);
            types.Add(result);
            element = TypeFormat.Text(result);
            stages.Add(new Stage(op, TypeFormat.Text(call.Method.Parameters[0].Type), element, location));
        }

        var terminal = Terminal(model, walk, element, cancellationToken, out var refusal);
        if (terminal is null)
        {
            return refusal!;
        }

        var parameters = TypeParameterReader.Read(types);
        if (parameters is null || !types.All(type => TypeSupport.CanBeNamed(type, model.Compilation)))
        {
            return PlanAttempt.Refuse(RefusalReason.TypeNotNameable, string.Empty);
        }

        var plan = new ChainPlan(root.Kind, TypeFormat.Text(root.Element), new EquatableArray<Stage>(stages.ToImmutable()), terminal, new EquatableArray<TypeParameter>(parameters.Value));
        var check = Emitter.Check(plan);
        return check.Accepted
            ? OutsideTree(model, walk, plan, cancellationToken)
            : PlanAttempt.Refuse(check.Refusal!.Value, FailingLink(walk, check.FailingLink));
    }

    private static PlanAttempt OutsideTree(
        SemanticModel model,
        ChainWalk walk,
        ChainPlan plan,
        CancellationToken cancellationToken) =>
        ExpressionTreeContext.Contains(model, walk.Links[^1], cancellationToken)
            ? PlanAttempt.Refuse(RefusalReason.ChainShapeNotSupported, string.Empty)
            : PlanAttempt.Accept(plan);

    private static string FailingLink(ChainWalk walk, int index) =>
        index >= 0 && index < walk.Links.Length ? LinkName.Of(walk.Links[index]) : string.Empty;

    private static Terminal? Terminal(SemanticModel model, ChainWalk walk, string element, CancellationToken cancellationToken, out PlanAttempt? refusal)
    {
        var last = walk.Links[^1];
        var name = LinkName.Of(last);
        var call = LinqCall.Bind(model.GetSymbolInfo(last, cancellationToken).Symbol as IMethodSymbol);
        refusal = null;
        if (call?.Terminal is not { } kind)
        {
            refusal = call?.Operator is null
                ? PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, name)
                : PlanAttempt.Refuse(RefusalReason.NoTerminal, string.Empty);
            return null;
        }

        if (LinkLocation.Of(model, last, cancellationToken) is not { } location)
        {
            refusal = PlanAttempt.Refuse(RefusalReason.LocationNotInterceptable, name);
            return null;
        }

        var input = call.Method.IsGenericMethod ? TypeFormat.Text(call.Method.TypeArguments[0]) : "int";
        if (input != element)
        {
            refusal = PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, name);
            return null;
        }

        return new Terminal(kind, TypeFormat.Text(call.Method.ReturnType), location, Arguments(call.Method));
    }

    private static EquatableArray<TerminalArgument> Arguments(IMethodSymbol method) => EquatableArray.From(
        method.Parameters.Select(parameter => new TerminalArgument(parameter.Name, TypeFormat.Text(parameter.Type))));
}
