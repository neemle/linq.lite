using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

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

        var rootType = model.GetTypeInfo(walk.Root, cancellationToken).Type;
        var first = model.GetSymbolInfo(walk.Links[0], cancellationToken).Symbol as IMethodSymbol;
        var root = OpenedRoot.Of(model, walk.Root, cancellationToken)
            ?? PlanRoot.At(model, walk.Root, rootType, LinqCall.Bind(first), cancellationToken);
        if (root is null)
        {
            return PlanAttempt.Refuse(RefusalReason.RootTypeNotSupported, string.Empty);
        }

        var types = new List<ITypeSymbol> { root.Element };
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

    internal static PlanAttempt? AddStage(
        SemanticModel model,
        InvocationExpressionSyntax link,
        List<ITypeSymbol> types,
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

        if (stages.Count == 0 && IsWider(call, types[0]))
        {
            types[0] = call.Method.TypeArguments[0];
        }

        var element = stages.Count == 0 ? TypeFormat.Text(types[0]) : stages[stages.Count - 1].ResultElementType;
        if (LinkArgument(model, link, call, element, cancellationToken) is not { } argument)
        {
            return PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, name);
        }

        var result = call.Method.TypeArguments[call.Method.TypeArguments.Length - 1];
        types.Add(argument.Type);
        types.Add(result);
        var text = TypeFormat.Text(argument.Type);
        var stage = new Stage(op, call.Argument, text, TypeFormat.Text(result), location, argument.OperandRoot);
        stages.Add(stage with { OperandShape = argument.Shape });
        return null;
    }

    private static bool IsWider(LinqCall call, ITypeSymbol root) =>
        call.Argument is ArgumentKind.Item or ArgumentKind.Sequence
        && SymbolEqualityComparer.Default.Equals(call.Method.TypeArguments[0], root)
        && TypeFormat.Text(call.Method.TypeArguments[0]) != TypeFormat.Text(root);

    private static (ITypeSymbol Type, RootKind? OperandRoot, OperandShape Shape)? LinkArgument(
        SemanticModel model,
        InvocationExpressionSyntax link,
        LinqCall call,
        string element,
        CancellationToken cancellationToken)
    {
        if (TypeFormat.Text(call.Method.TypeArguments[0]) != element)
        {
            return null;
        }

        if (call.Argument != ArgumentKind.Sequence)
        {
            return (call.Method.Parameters[0].Type, null, OperandShape.Open);
        }

        var type = model.GetTypeInfo(link.ArgumentList.Arguments[0].Expression, cancellationToken).Type;
        return PlanRoot.Of(type, model.Compilation) is { } operand && TypeFormat.Text(operand.Element) == element
            ? (type!.WithNullableAnnotation(NullableAnnotation.None), operand.Kind, OperandShape.Open)
            : (call.Method.Parameters[0].Type, RootKind.Collection, ShapeOf(type));
    }

    private static OperandShape ShapeOf(ITypeSymbol? operand) => operand switch
    {
        { SpecialType: SpecialType.System_String } => OperandShape.Text,
        { TypeKind: TypeKind.Class or TypeKind.Struct or TypeKind.Array } => OperandShape.Closed,
        _ => OperandShape.Open,
    };

    private static PlanAttempt Planned(
        SemanticModel model,
        ChainWalk walk,
        PlanRoot root,
        List<ITypeSymbol> types,
        ImmutableArray<Stage> stages,
        Terminal terminal,
        CancellationToken cancellationToken)
    {
        if (!root.FitsGenericSites(types))
        {
            return PlanAttempt.Refuse(RefusalReason.RootTypeNotSupported, string.Empty);
        }

        var plan = Plan(root, stages, terminal, types, model.Compilation);
        return plan is not null && CanWriteClosedAccumulator(model, walk, terminal.Kind, stages, cancellationToken)
            ? Checked(model, walk, plan, cancellationToken)
            : PlanAttempt.Refuse(RefusalReason.TypeNotNameable, string.Empty);
    }

    private static ChainPlan? Plan(
        PlanRoot root,
        ImmutableArray<Stage> stages,
        Terminal terminal,
        List<ITypeSymbol> types,
        Compilation compilation)
    {
        List<ITypeSymbol> written = [.. types, .. root.Written ?? []];
        var parameters = TypeParameterReader.Read(written);
        if (parameters is null || !TypeSupport.CanBeWritten(written, !parameters.Value.IsEmpty, compilation))
        {
            return null;
        }

        return new ChainPlan(
            root.Kind,
            TypeFormat.Text(types[0]),
            new EquatableArray<Stage>(stages),
            terminal,
            new EquatableArray<TypeParameter>(parameters.Value),
            root.Collection,
            root.Opening);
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

    private static bool CanWriteClosedAccumulator(
        SemanticModel model,
        ChainWalk walk,
        TerminalKind kind,
        IEnumerable<Stage> stages,
        CancellationToken cancellationToken)
    {
        if (!TerminalForms.Folds(kind) || stages.All(stage => !OperatorTraits.Maps(stage.Operator)))
        {
            return true;
        }

        var symbol = (IMethodSymbol)model.GetSymbolInfo(walk.Links[^1], cancellationToken).Symbol!;
        var written = symbol.TypeArguments.Skip(1).ToArray();
        return TypeParameterReader.Read(written) is not { IsEmpty: true }
            || TypeSupport.CanBeWritten(written, false, model.Compilation);
    }

    private static PlanAttempt? TableRefusal(
        ChainWalk walk,
        RootKind root,
        List<ITypeSymbol> types,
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
        List<ITypeSymbol> types,
        IReadOnlyList<Stage> stages,
        PlanAttempt later) =>
        later.Reason == RefusalReason.LinkOutsideUnitTable && OpenLink(walk, root, types, stages) is { } open
            ? open
            : later;

    private static PlanAttempt? OpenLink(
        ChainWalk walk,
        RootKind root,
        List<ITypeSymbol> types,
        IReadOnlyList<Stage> stages) =>
        TypeParameterReader.Read(types) is { IsEmpty: false } && UnitTable.OpenLink(root, stages) is { } index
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
            : CompilationSupport.Refusal(model, last, plan);
        return reason is { } refused ? PlanAttempt.Refuse(refused, string.Empty) : PlanAttempt.Accept(plan);
    }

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

        var source = SpelledSource(call.Method, kind, bound, types);
        var result = TypeFormat.Text(call.Method.ReturnType);
        var linq = call.Method.ContainingAssembly.Identity.Version.Major;
        return new Terminal(kind, result, location, Arguments(call.Method), source, linq);
    }

    private static string? SpelledSource(
        IMethodSymbol method,
        TerminalKind kind,
        ITypeSymbol? bound,
        List<ITypeSymbol> types)
    {
        if (bound is null || !TerminalForms.SpellsSource(kind))
        {
            return null;
        }

        types.Add(bound);
        types.AddRange(method.TypeArguments.Skip(1));
        return TypeFormat.Text(bound);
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
