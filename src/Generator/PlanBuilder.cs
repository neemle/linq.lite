using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using EmitLocation = LinqLite.Emit.Location;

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

        if (ChainLimit.IsExceededBy(walk))
        {
            return PlanAttempt.Refuse(RefusalReason.ChainTooLong, string.Empty);
        }

        if (Root(model, walk, cancellationToken, out var unrooted) is not { } root)
        {
            return unrooted!;
        }

        var types = new PlanTypes(model.Compilation, root.Element);
        var stages = ImmutableArray.CreateBuilder<Stage>();
        for (var index = 0; index < walk.Links.Length - 1; index++)
        {
            if (AddStage(model, walk.Links[index], types, stages, cancellationToken) is { } stopped)
            {
                return Earliest(walk, root.Kind, types, stages, stopped);
            }
        }

        var terminal = Terminal(model, walk, types, cancellationToken, out var refusal);
        if (terminal is null)
        {
            return Earliest(walk, root.Kind, types, stages, refusal!);
        }

        return TableRefusal(walk, root.Kind, types, stages, terminal.Kind)
            ?? Planned(model, walk, root, types, stages.ToImmutable(), terminal, cancellationToken);
    }

    private static PlanRoot? Root(
        SemanticModel model,
        ChainWalk walk,
        CancellationToken cancellationToken,
        out PlanAttempt? refusal)
    {
        var root = PlanRoot.At(model, walk.Root, cancellationToken);
        refusal = root is null ? PlanAttempt.Refuse(RefusalReason.RootTypeNotSupported, string.Empty)
            : RootTraits.Generated(root.Kind) && root.Location is null
                ? PlanAttempt.Refuse(RefusalReason.LocationNotInterceptable, root.Kind.ToString())
            : null;
        return refusal is null ? root : null;
    }

    internal static PlanAttempt? AddStage(
        SemanticModel model,
        InvocationExpressionSyntax link,
        PlanTypes types,
        ImmutableArray<Stage>.Builder stages,
        CancellationToken cancellationToken)
    {
        var name = LinkName.Of(link);
        var call = LinqCall.Bind(model.GetSymbolInfo(link, cancellationToken).Symbol as IMethodSymbol);
        if (call?.Operator is not { } op)
        {
            return PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, name);
        }

        if (LinkLocation.Of(model, link, cancellationToken) is not { } location)
        {
            return PlanAttempt.Refuse(RefusalReason.LocationNotInterceptable, name);
        }

        var element = stages.Count == 0 ? types.Text(types.Root) : stages[stages.Count - 1].ResultElementType;
        if (LinkArgument(model, link, (call, element), types, cancellationToken) is not { } argument)
        {
            return PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, name);
        }

        var result = call.Method.TypeArguments[call.Method.TypeArguments.Length - 1];
        types.Add(argument.Type);
        types.Add(result);
        var text = types.Text(argument.Type);
        stages.Add(new Stage(
            op, call.Argument, text, types.Text(result), location, argument.OperandRoot, argument.OperandLocation));
        return null;
    }

    private static (ITypeSymbol Type, RootKind? OperandRoot, EmitLocation? OperandLocation)? LinkArgument(
        SemanticModel model,
        InvocationExpressionSyntax link,
        (LinqCall Call, string Element) read,
        PlanTypes types,
        CancellationToken cancellationToken)
    {
        var (call, element) = read;
        if (types.Text(call.Method.TypeArguments[0]) != element)
        {
            return null;
        }

        if (call.Argument != ArgumentKind.Sequence)
        {
            return (call.Method.Parameters[0].Type, null, null);
        }

        var expression = link.ArgumentList.Arguments[0].Expression;
        var type = model.GetTypeInfo(expression, cancellationToken).Type;
        return Operand(model, expression, type, cancellationToken) is { } operand
            && types.Text(operand.Element) == element
                ? (type!.WithNullableAnnotation(NullableAnnotation.None), operand.Kind, operand.Location)
                : null;
    }

    // A Range or Repeat call written as the operand is intercepted itself; an operand of another form is by its type.
    private static PlanRoot? Operand(
        SemanticModel model,
        ExpressionSyntax expression,
        ITypeSymbol? type,
        CancellationToken cancellationToken)
    {
        var written = ReportSyntax.Unparenthesized(expression);
        if (written is not InvocationExpressionSyntax call || !PlanRoot.IsCall(model, call, cancellationToken))
        {
            return PlanRoot.Of(type, model.Compilation);
        }

        var generated = PlanRoot.At(model, call, cancellationToken);
        return generated?.Location is null ? null : generated;
    }

    private static PlanAttempt Planned(
        SemanticModel model,
        ChainWalk walk,
        PlanRoot root,
        PlanTypes types,
        ImmutableArray<Stage> stages,
        Terminal terminal,
        CancellationToken cancellationToken)
    {
        var plan = Plan(root, stages, terminal, types);
        return plan is not null
            ? Checked(model, walk, plan, cancellationToken)
            : PlanAttempt.Refuse(RefusalReason.TypeNotNameable, string.Empty);
    }

    private static ChainPlan? Plan(
        PlanRoot root,
        ImmutableArray<Stage> stages,
        Terminal terminal,
        PlanTypes types)
    {
        if (!types.AreBound())
        {
            return null;
        }

        return new ChainPlan(
            root.Kind,
            types.Text(root.Element),
            new EquatableArray<Stage>(stages),
            terminal,
            new EquatableArray<TypeParameter>(types.Parameters()),
            root.Location);
    }

    private static PlanAttempt Checked(
        SemanticModel model,
        ChainWalk walk,
        ChainPlan plan,
        CancellationToken cancellationToken)
    {
        var check = Emitter.Check(plan);
        return check.Accepted
            ? OutsideTree(model, walk, plan, cancellationToken)
            : PlanAttempt.Refuse(check.Refusal!.Value, FailingLink(walk, check.FailingLink));
    }

    private static PlanAttempt? TableRefusal(
        ChainWalk walk,
        RootKind root,
        PlanTypes types,
        IReadOnlyList<Stage> stages,
        TerminalKind terminal)
    {
        if (stages.All(stage => stage.ArgumentKind == ArgumentKind.Delegate))
        {
            return null;
        }

        var fold = UnitTable.Fold(root, stages.Select(stage => stage.Operator), terminal);
        return OpenLink(walk, root, types, stages)
            ?? (fold.Accepted
                ? null
                : PlanAttempt.Refuse(fold.Refusal!.Value, FailingLink(walk, fold.FailingLink)));
    }

    // A link that only a generic call site refuses comes before whatever a later link is refused for.
    private static PlanAttempt Earliest(
        ChainWalk walk,
        RootKind root,
        PlanTypes types,
        IReadOnlyList<Stage> stages,
        PlanAttempt later) =>
        later.Reason == RefusalReason.LinkOutsideUnitTable && OpenLink(walk, root, types, stages) is { } open
            ? open
            : later;

    private static PlanAttempt? OpenLink(
        ChainWalk walk,
        RootKind root,
        PlanTypes types,
        IReadOnlyList<Stage> stages) =>
        !types.Parameters().IsEmpty && UnitTable.OpenLink(root, stages) is { } index
            ? PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, FailingLink(walk, index))
            : null;

    private static PlanAttempt OutsideTree(
        SemanticModel model,
        ChainWalk walk,
        ChainPlan plan,
        CancellationToken cancellationToken)
    {
        var last = walk.Links[^1];
        var reason = ExpressionTreeContext.Contains(model, last, cancellationToken)
            ? RefusalReason.ChainShapeNotSupported
            : CompilationSupport.Refusal(model, last, cancellationToken);
        return reason is { } refused ? PlanAttempt.Refuse(refused, string.Empty) : PlanAttempt.Accept(plan);
    }

    private static string FailingLink(ChainWalk walk, int index) =>
        index >= 0 && index < walk.Links.Length ? LinkName.Of(walk.Links[index]) : string.Empty;

    private static Terminal? Terminal(
        SemanticModel model,
        ChainWalk walk,
        PlanTypes types,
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
        if (!Fits(model.Compilation, kind, bound, types))
        {
            refusal = PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, name);
            return null;
        }

        var source = SpelledSource(call.Method, kind, bound, types);
        var result = types.Text(call.Method.ReturnType);
        var linq = call.Method.ContainingAssembly.Identity.Version.Major;
        return new Terminal(kind, result, location, Arguments(call.Method, types), source, linq);
    }

    private static string? SpelledSource(
        IMethodSymbol method,
        TerminalKind kind,
        ITypeSymbol? bound,
        PlanTypes types)
    {
        if (bound is null || !TerminalForms.SpellsSource(kind))
        {
            return null;
        }

        types.Add(bound);
        types.AddRange(method.TypeArguments.Skip(1));
        return types.Text(bound);
    }

    private static bool Fits(Compilation compilation, TerminalKind kind, ITypeSymbol? bound, PlanTypes types)
    {
        if (bound is null)
        {
            return types.Text(types.Last) == "int";
        }

        return TerminalForms.SpellsSource(kind)
            ? compilation.ClassifyCommonConversion(bound, types.Last).IsIdentity
            : types.Text(bound) == types.Text(types.Last);
    }

    private static EquatableArray<TerminalArgument> Arguments(IMethodSymbol method, PlanTypes types) =>
        EquatableArray.From(method.Parameters.Select(
            parameter => new TerminalArgument(parameter.Name, types.Text(parameter.Type))));
}
