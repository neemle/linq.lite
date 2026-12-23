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
        if (!walk.IsWhole)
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
            var result = call.Method.TypeArguments.Length == 1 ? input : call.Method.TypeArguments[1];
            if (TypeFormat.Text(input) != element)
            {
                return PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, name);
            }

            types.Add(call.Method.Parameters[0].Type);
            types.Add(result);
            element = TypeFormat.Text(result);
            var argument = TypeFormat.Text(call.Method.Parameters[0].Type);
            stages.Add(new Stage(op, call.Argument, argument, element, location));
        }

        var terminal = Terminal(model, walk, types, cancellationToken, out var refusal);
        if (terminal is null)
        {
            return refusal!;
        }

        return CountRefusal(walk, root.Kind, stages, terminal.Kind)
            ?? Planned(model, walk, root, types, stages.ToImmutable(), terminal, cancellationToken);
    }

    private static PlanAttempt Planned(
        SemanticModel model,
        ChainWalk walk,
        PlanRoot root,
        List<ITypeSymbol> types,
        ImmutableArray<Stage> stages,
        Terminal terminal,
        CancellationToken cancellationToken)
    {
        var parameters = TypeParameterReader.Read(types);
        if (parameters is null || !TypeSupport.CanBeWritten(types, !parameters.Value.IsEmpty, model.Compilation)
            || !CanWriteClosedAccumulator(model, walk, terminal.Kind, stages, cancellationToken))
        {
            return PlanAttempt.Refuse(RefusalReason.TypeNotNameable, string.Empty);
        }

        var plan = new ChainPlan(
            root.Kind,
            TypeFormat.Text(root.Element),
            new EquatableArray<Stage>(stages),
            terminal,
            new EquatableArray<TypeParameter>(parameters.Value));
        var check = Emitter.Check(plan);
        return check.Accepted
            ? OutsideTree(model, walk, plan, cancellationToken)
            : PlanAttempt.Refuse(check.Refusal!.Value, FailingLink(walk, check.FailingLink));
    }

    private static bool CanWriteClosedAccumulator(
        SemanticModel model,
        ChainWalk walk,
        TerminalKind kind,
        IEnumerable<Stage> stages,
        CancellationToken cancellationToken)
    {
        if (!TerminalForms.Folds(kind) || stages.All(stage => stage.Operator != OperatorKind.Select))
        {
            return true;
        }

        var symbol = (IMethodSymbol)model.GetSymbolInfo(walk.Links[^1], cancellationToken).Symbol!;
        var written = symbol.TypeArguments.Skip(1).ToArray();
        return TypeParameterReader.Read(written) is not { IsEmpty: true }
            || TypeSupport.CanBeWritten(written, false, model.Compilation);
    }

    private static PlanAttempt? CountRefusal(
        ChainWalk walk,
        RootKind root,
        IReadOnlyList<Stage> stages,
        TerminalKind terminal)
    {
        if (stages.All(stage => stage.ArgumentKind != ArgumentKind.Count))
        {
            return null;
        }

        var fold = UnitTable.Fold(root, stages.Select(stage => stage.Operator), terminal);
        return fold.Accepted
            ? null
            : PlanAttempt.Refuse(fold.Refusal!.Value, FailingLink(walk, fold.FailingLink));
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

    private static Terminal? Terminal(
        SemanticModel model,
        ChainWalk walk,
        List<ITypeSymbol> types,
        CancellationToken cancellationToken,
        out PlanAttempt? refusal)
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

        var bound = call.Method.IsGenericMethod ? call.Method.TypeArguments[0] : null;
        if (!Fits(model.Compilation, kind, bound, types[^1]))
        {
            refusal = PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, name);
            return null;
        }

        var source = bound is not null && TerminalForms.SpellsSource(kind) ? bound : null;
        if (source is not null)
        {
            types.Add(source);
            types.AddRange(call.Method.TypeArguments.Skip(1));
        }

        var written = source is null ? null : TypeFormat.Text(source);
        return new Terminal(kind, TypeFormat.Text(call.Method.ReturnType), location, Arguments(call.Method), written);
    }

    private static bool Fits(Compilation compilation, TerminalKind kind, ITypeSymbol? bound, ITypeSymbol last)
    {
        if (bound is null)
        {
            return TypeFormat.Text(last) == "int";
        }

        return TerminalForms.SpellsSource(kind)
            ? compilation.ClassifyCommonConversion(bound, last).IsIdentity
            : TypeFormat.Text(bound) == TypeFormat.Text(last);
    }

    private static EquatableArray<TerminalArgument> Arguments(IMethodSymbol method) => EquatableArray.From(
        method.Parameters.Select(parameter => new TerminalArgument(parameter.Name, TypeFormat.Text(parameter.Type))));
}
