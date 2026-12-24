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

        if (ChainLimit.IsExceededBy(model, walk, cancellationToken))
        {
            return PlanAttempt.Refuse(RefusalReason.ChainTooLong, string.Empty);
        }

        if (Root(model, walk, cancellationToken) is not { } root)
        {
            return PlanAttempt.Refuse(RefusalReason.RootTypeNotSupported, string.Empty);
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

        return TableRefusal(walk, root.Kind, types, stages, terminal)
            ?? Planned(model, walk, root, types, stages.ToImmutable(), terminal, cancellationToken);
    }

    internal static PlanRoot? Root(SemanticModel model, ChainWalk walk, CancellationToken cancellationToken)
    {
        var type = model.GetTypeInfo(walk.Root, cancellationToken).Type;
        var first = LinkSymbol.Of(model, walk.Links[0], cancellationToken);
        var root = OpenedRoot.Of(model, walk.Root, cancellationToken)
            ?? PlanRoot.At(walk.Root, type, LinqCall.Bind(first), model.Compilation);
        return root is null ? null : WiderArray.Read(model.Compilation, root, first?.TypeArguments.FirstOrDefault());
    }

    internal static PlanAttempt? AddStage(
        SemanticModel model,
        SyntaxNode link,
        PlanTypes types,
        ImmutableArray<Stage>.Builder stages,
        CancellationToken cancellationToken)
    {
        var name = LinkName.Of(link);
        var call = Bound(model, link, cancellationToken);
        if (call?.Operator is not { } op)
        {
            return PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, name);
        }

        if (Located(model, link, cancellationToken) is not { } location)
        {
            return Unlocated(link, name);
        }

        var (made, consumed) = (types.Last, call.Method.TypeArguments[0]);
        if (op is OperatorKind.TakeLast or OperatorKind.SkipLast)
        {
            return AddFromEnd(model.Compilation, call, types, stages, location, name);
        }

        if (LinkArgument(model, link, call, made, cancellationToken) is not { } argument)
        {
            return PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, name);
        }

        if (Produced(op, call.Method) is not { } result)
        {
            return PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, name);
        }

        var read = argument.Type ?? result;
        types.Add(consumed);
        types.Add(read);
        var stage = new Stage(
            op,
            call.Argument,
            types.Text(read),
            types.Text(result),
            location,
            argument.OperandRoot,
            ElementSpelling.Respelled(types, consumed, made),
            !ElementSpelling.IsSame(model.Compilation, consumed, made));
        stages.Add(Described(stage, call, types, consumed, model));
        types.Add(result);
        return null;
    }

    // Null where the link cannot be generated.
    private static ITypeSymbol? Produced(OperatorKind op, IMethodSymbol method) =>
        HasNullableKeys(op, method) ? null
        : OperatorTraits.Later(op) ? Yielded(method)
        : method.TypeArguments[method.TypeArguments.Length - 1];

    private static Stage Described(
        Stage stage,
        LinqCall call,
        PlanTypes types,
        ITypeSymbol consumed,
        SemanticModel model) =>
        OperatorTraits.Later(stage.Operator) ? Quieted(Named(stage, call, types), consumed, model) : stage;

    private static PlanAttempt? AddFromEnd(
        Compilation compilation,
        LinqCall call,
        PlanTypes types,
        ImmutableArray<Stage>.Builder stages,
        LinqLite.Emit.Location location,
        string name)
    {
        var (made, consumed) = (types.Last, call.Method.TypeArguments[0]);
        if (!IsRead(compilation, consumed, made) || compilation.GetTypeByMetadataName("System.Range") is not { } range)
        {
            return PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, name);
        }

        types.Add(consumed);
        types.Add(range);
        types.Add(consumed);
        stages.Add(new Stage(
            OperatorKind.TakeRange,
            ArgumentKind.Range,
            types.Text(range),
            types.Text(consumed),
            location,
            null,
            ElementSpelling.Respelled(types, consumed, made),
            !ElementSpelling.IsSame(compilation, consumed, made))
        {
            Origin = call.Operator,
            TypeArguments = EquatableArray.From(new[] { types.Text(consumed) }),
        });
        return null;
    }

    // A join skips the inner elements whose key is null, which ToLookup keeps: the key has to be never null.
    private static bool HasNullableKeys(OperatorKind op, IMethodSymbol method) =>
        op is OperatorKind.Join or OperatorKind.LeftJoin or OperatorKind.GroupJoin
        && (!method.TypeArguments[2].IsValueType
            || method.TypeArguments[2].OriginalDefinition.SpecialType == SpecialType.System_Nullable_T);

    private static Stage Quieted(Stage stage, ITypeSymbol element, SemanticModel model) =>
        stage.ArgumentKind != ArgumentKind.Comparer
        && stage.Rest.All(argument => argument.Kind != ArgumentKind.Comparer)
        && QuietTypes.IsQuiet(element, model.Compilation)
            ? stage with { Quiet = true, Width = QuietTypes.Width(element, model.Compilation) }
            : stage;

    private static Stage Named(Stage stage, LinqCall call, PlanTypes types)
    {
        var method = call.Method.ReducedFrom ?? call.Method;
        var written = call.Method.TypeArguments;
        types.AddRange(written);
        types.AddRange(call.Parameters.Select(parameter => parameter.Type));
        return stage with
        {
            ParamName = call.Parameters.Length > 0 ? call.Parameters[0].Name : null,
            SourceName = method.Parameters[0].Name,
            TypeArguments = EquatableArray.From(written.Select(types.Text).ToList()),
            Rest = new EquatableArray<StageArgument>(LaterCalls.Rest(call, types)),
        };
    }

    private static ITypeSymbol? Yielded(IMethodSymbol method) =>
        method.ReturnType is INamedTypeSymbol { TypeArguments.Length: 1 } sequence ? sequence.TypeArguments[0] : null;

    private static LinqCall? Bound(SemanticModel model, SyntaxNode link, CancellationToken cancellationToken) =>
        QueryRecords.IsTaken(link) ? LinqCall.Bind(LinkSymbol.Of(model, link, cancellationToken)) : null;

    private static EmitLocation? Located(
        SemanticModel model,
        SyntaxNode link,
        CancellationToken cancellationToken) => link is InvocationExpressionSyntax call
        ? LinkLocation.Of(model, call, cancellationToken)
        : QueryRecords.Anchor(model, link, cancellationToken);

    private static PlanAttempt Unlocated(SyntaxNode link, string name) => link is InvocationExpressionSyntax
        ? PlanAttempt.Refuse(RefusalReason.LocationNotInterceptable, name)
        : PlanAttempt.Refuse(RefusalReason.QuerySyntax, string.Empty);

    private static (ITypeSymbol? Type, RootKind? OperandRoot)? LinkArgument(
        SemanticModel model,
        SyntaxNode link,
        LinqCall call,
        ITypeSymbol made,
        CancellationToken cancellationToken)
    {
        if (!IsRead(model.Compilation, call.Method.TypeArguments[0], made))
        {
            return null;
        }

        if (call.Argument == ArgumentKind.None)
        {
            return (null, null);
        }

        if (call.Argument == ArgumentKind.Operand)
        {
            var given = LinkSource.Operand((InvocationExpressionSyntax)link, call.Method);
            var other = model.GetTypeInfo(given, cancellationToken).Type;
            return (call.Parameters[0].Type, PlanRoot.Of(other, model.Compilation)?.Kind);
        }

        if (call.Argument != ArgumentKind.Sequence)
        {
            return (call.Parameters[0].Type, null);
        }

        var operandOf = (InvocationExpressionSyntax)link;
        var type = model.GetTypeInfo(LinkSource.Operand(operandOf, call.Method), cancellationToken).Type;
        if (PlanRoot.Of(type, model.Compilation) is { } operand)
        {
            var read = WiderArray.Read(model.Compilation, operand, made);
            if (ElementSpelling.IsSame(model.Compilation, read.Element, made))
            {
                return read == operand
                    ? (type!.WithNullableAnnotation(NullableAnnotation.None), operand.Kind)
                    : (model.Compilation.CreateArrayTypeSymbol(made), operand.Kind);
            }
        }

        return ElementSpelling.IsSame(model.Compilation, call.Method.TypeArguments[0], made)
            ? (call.Parameters[0].Type, RootKind.Collection)
            : null;
    }

    private static bool IsRead(Compilation compilation, ITypeSymbol read, ITypeSymbol made) =>
        ElementSpelling.IsSame(compilation, read, made) || WiderArray.Widens(compilation, made, read);

    private static PlanAttempt Planned(
        SemanticModel model,
        ChainWalk walk,
        PlanRoot root,
        PlanTypes types,
        ImmutableArray<Stage> stages,
        Terminal terminal,
        CancellationToken cancellationToken)
    {
        if (!root.FitsGenericSites(types))
        {
            return PlanAttempt.Refuse(RefusalReason.RootTypeNotSupported, string.Empty);
        }

        var plan = Plan(root, stages, terminal, types, model.Compilation);
        return plan is not null
            ? Checked(model, walk, plan, cancellationToken)
            : PlanAttempt.Refuse(RefusalReason.TypeNotNameable, string.Empty);
    }

    private static ChainPlan? Plan(
        PlanRoot root,
        ImmutableArray<Stage> stages,
        Terminal terminal,
        PlanTypes types,
        Compilation compilation)
    {
        if (!types.AreBound() || !TypeSupport.AreBound(root.Written ?? [], compilation))
        {
            return null;
        }

        return new ChainPlan(
            root.Kind,
            types.Text(root.Element),
            new EquatableArray<Stage>(stages),
            terminal,
            new EquatableArray<TypeParameter>(types.Parameters()),
            root.Collection,
            root.Opening)
        {
            Language = LanguageForms.Of(compilation),
        };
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
        Terminal terminal)
    {
        if (!terminal.Viewed && stages.All(stage => stage.ArgumentKind == ArgumentKind.Delegate && !stage.Viewed))
        {
            return null;
        }

        var fold = UnitTable.Fold(root, stages, terminal);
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
            : CompilationSupport.Refusal(model, last, cancellationToken) ?? OpenQuery(walk, plan);
        return reason is { } refused
            ? PlanAttempt.Refuse(refused, string.Empty)
            : PlanAttempt.Accept(QueryRecords.Filled(walk, plan, cancellationToken));
    }

    // The patch step has no token for a generic method of one set of type arguments.
    private static RefusalReason? OpenQuery(ChainWalk walk, ChainPlan plan) =>
        walk.HasClauses && plan.TypeParameters.Length > 0 ? RefusalReason.QuerySyntax : null;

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
        var call = Bound(model, last, cancellationToken);
        refusal = null;
        if (call?.Terminal is not { } kind)
        {
            refusal = call?.Operator is null
                ? PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, name)
                : PlanAttempt.Refuse(RefusalReason.NoTerminal, string.Empty);
            return null;
        }

        if (LinkLocation.Of(model, (InvocationExpressionSyntax)last, cancellationToken) is not { } location)
        {
            refusal = PlanAttempt.Refuse(RefusalReason.LocationNotInterceptable, name);
            return null;
        }

        var bound = call.Method.IsGenericMethod ? call.Method.TypeArguments[0] : null;
        var made = types.Last;
        if (!(bound is null ? types.Text(made) == "int" : IsRead(model.Compilation, bound, made)))
        {
            refusal = PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, name);
            return null;
        }

        var source = SpelledSource(call.Method, kind, bound, types);
        var result = types.Text(call.Method.ReturnType);
        var linq = call.Method.ContainingAssembly.Identity.Version.Major;
        var viewed = bound is not null && !ElementSpelling.IsSame(model.Compilation, bound, made);
        return new Terminal(kind, result, location, Arguments(call, types), source, linq, viewed);
    }

    private static string? SpelledSource(
        IMethodSymbol method,
        TerminalKind kind,
        ITypeSymbol? bound,
        PlanTypes types)
    {
        if (bound is null
            || (!TerminalForms.SpellsSource(kind) && ElementSpelling.Respelled(types, bound, types.Last) is null))
        {
            return null;
        }

        types.Add(bound);
        types.AddRange(method.TypeArguments.Skip(1));
        return types.Text(bound);
    }

    private static EquatableArray<TerminalArgument> Arguments(LinqCall call, PlanTypes types) => EquatableArray.From(
        call.Parameters.Select(parameter => new TerminalArgument(parameter.Name, types.Text(parameter.Type))));
}
