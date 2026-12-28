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

// A walked chain becomes a plan, or the refusal of the first link that no plan can hold.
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

        if (Root(model, walk, cancellationToken, out var unrooted) is not { } found)
        {
            return unrooted!;
        }

        var root = SequenceRoot.Of(model, walk, found, cancellationToken);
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

        var unwritten = UnnamedResult.Of(root, stages, terminal, types);
        return TableRefusal(walk, root.Kind, unwritten is null ? types : null, stages, terminal)
            ?? Planned(model, walk, root, types, Sequenced(root, stages.ToImmutable()), terminal, cancellationToken);
    }

    internal static PlanRoot? Root(
        SemanticModel model,
        ChainWalk walk,
        CancellationToken cancellationToken,
        out PlanAttempt? refusal)
    {
        var type = model.GetTypeInfo(walk.Root, cancellationToken).Type;
        var first = LinkSymbol.Of(model, walk.Links[0], cancellationToken);
        var root = OpenedRoot.Of(model, walk.Root, cancellationToken)
            ?? PlanRoot.Generated(model, walk.Root, cancellationToken)
            ?? PlanRoot.At(model, walk.Root, type, LinqCall.Bind(first), cancellationToken)
            ?? ProvenSource.Of(model, ReportSyntax.Unparenthesized(walk.Root), cancellationToken);
        refusal = root is null ? PlanAttempt.Refuse(RefusalReason.RootTypeNotSupported, string.Empty)
            : RootTraits.Generated(root.Kind) && root.Location is null
                ? PlanAttempt.Refuse(RefusalReason.LocationNotInterceptable, root.Kind.ToString())
            : null;
        return refusal is null ? WiderArray.Read(model.Compilation, root!, Widening(first)) : null;
    }

    private static ITypeSymbol? Widening(IMethodSymbol? first) =>
        LinqCall.Bind(first)?.Operator is { } op && OperatorTraits.Orders(op)
            ? null
            : first?.TypeArguments.FirstOrDefault();

    internal static PlanAttempt? AddStage(
        SemanticModel model,
        SyntaxNode link,
        PlanTypes types,
        ImmutableArray<Stage>.Builder stages,
        CancellationToken cancellationToken)
    {
        var name = LinkName.Of(link);
        if (Converting(model, link, cancellationToken) is { } converting)
        {
            return AddConversion(model, converting, types, stages);
        }

        var bound = Linked(Bound(model, link, cancellationToken), types, stages);
        var call = AnonymousKey.Erased(model.Compilation, bound);
        if (call?.Operator is not { } op)
        {
            return PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, name);
        }

        if (Located(model, link, cancellationToken) is not { } location)
        {
            return Unlocated(link, name);
        }

        WidenFirst(call, types, stages.Count);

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
            !ElementSpelling.IsSame(model.Compilation, consumed, made),
            argument.OperandLocation);
        var shaped = stage with { OperandShape = argument.Shape, ErasedKey = call != bound };
        stages.Add(Described(shaped, call, types, consumed, model));
        types.Add(result);
        return null;
    }

    private static ConvertingLink? Converting(
        SemanticModel model,
        SyntaxNode link,
        CancellationToken cancellationToken) => link is InvocationExpressionSyntax call
        ? ConvertingLink.Of(model, call, cancellationToken)
        : null;

    private static PlanAttempt? AddConversion(
        SemanticModel model,
        ConvertingLink converting,
        PlanTypes types,
        ImmutableArray<Stage>.Builder stages)
    {
        var name = LinkName.Of(converting.Call);
        if (!ElementSpelling.IsSame(model.Compilation, converting.Consumed, types.Last))
        {
            return PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, name);
        }

        if (LinkLocation.Of(model, converting.Call, default) is not { } location)
        {
            return PlanAttempt.Refuse(RefusalReason.LocationNotInterceptable, name);
        }

        types.Add(converting.Result);
        var result = types.Text(converting.Result);
        stages.Add(new Stage(converting.Operator, ArgumentKind.None, result, result, location)
        {
            SourceName = "source",
            TypeArguments = EquatableArray.From(new[] { result }),
            Upcast = converting.Upcast,
        });
        return null;
    }

    private static LinqCall? Linked(LinqCall? call, PlanTypes types, ImmutableArray<Stage>.Builder stages)
    {
        if (call?.Operator is not { } bound)
        {
            return null;
        }

        var op = Ordered(bound, stages);
        return IsLeftSort(call, op, types) ? null : call with { Operator = op };
    }

    private static OperatorKind Ordered(OperatorKind op, ImmutableArray<Stage>.Builder stages) =>
        op is OperatorKind.Skip or OperatorKind.Take && stages.Any(stage => OperatorTraits.Orders(stage.Operator))
            ? op == OperatorKind.Skip ? OperatorKind.OrderedSkip : OperatorKind.OrderedTake
            : op == OperatorKind.Take && stages.Any(FansOut) ? OperatorKind.FannedTake
            : op;

    private static bool FansOut(Stage stage) => stage.Operator is OperatorKind.Join or OperatorKind.LeftJoin;

    private static bool IsLeftSort(LinqCall call, OperatorKind op, PlanTypes types) =>
        (OperatorTraits.Orders(op) || OperatorTraits.Windows(op))
        && types.Text(call.Method.TypeArguments[0]) != types.Text(types.Last);

    private static ITypeSymbol? Produced(OperatorKind op, IMethodSymbol method) =>
        OperatorTraits.Later(op) ? Yielded(method)
        : method.TypeArguments[method.TypeArguments.Length - 1];

    private static Stage Described(
        Stage stage,
        LinqCall call,
        PlanTypes types,
        ITypeSymbol consumed,
        SemanticModel model) =>
        OperatorTraits.Later(stage.Operator)
            ? Quieted(Named(stage, call, types), Told(stage.Operator, call, consumed), model)
            : stage;

    private static ITypeSymbol Told(OperatorKind op, LinqCall call, ITypeSymbol consumed) =>
        OperatorTraits.Orders(op) ? call.Method.TypeArguments[call.Method.TypeArguments.Length - 1] : consumed;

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

    private static Stage Quieted(Stage stage, ITypeSymbol element, SemanticModel model) =>
        stage.ArgumentKind != ArgumentKind.Comparer
        && stage.Rest.All(argument => argument.Kind != ArgumentKind.Comparer)
        && QuietTypes.IsQuiet(element, model.Compilation)
            ? stage with
            {
                Quiet = true,
                Width = QuietTypes.Width(element, model.Compilation),
                SortKey = SortKeys.Of(element),
                SignedKey = SortKeys.IsSignedWord(element),
            }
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
            OverArray = method.OriginalDefinition.Parameters[0].Type is IArrayTypeSymbol,
            TypeArguments = EquatableArray.From(written.Select(types.Text).ToList()),
            Rest = new EquatableArray<StageArgument>(LaterCalls.Rest(call, types)),
        };
    }

    private static ITypeSymbol? Yielded(IMethodSymbol method) =>
        method.ReturnType is INamedTypeSymbol { TypeArguments.Length: 1 } sequence ? sequence.TypeArguments[0] : null;

    private static void WidenFirst(LinqCall call, PlanTypes types, int stages)
    {
        if (stages == 0 && IsWider(call, types.Root))
        {
            types.Widen(call.Method.TypeArguments[0]);
        }
    }

    private static bool IsWider(LinqCall call, ITypeSymbol root) =>
        call.Argument is ArgumentKind.Item or ArgumentKind.Sequence
        && SymbolEqualityComparer.Default.Equals(call.Method.TypeArguments[0], root)
        && TypeFormat.Text(call.Method.TypeArguments[0]) != TypeFormat.Text(root);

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

    private static (ITypeSymbol? Type, RootKind? OperandRoot, EmitLocation? OperandLocation, OperandShape Shape)?
        LinkArgument(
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
            return (null, null, null, OperandShape.Open);
        }

        if (call.Argument == ArgumentKind.Operand)
        {
            var given = LinkSource.Operand((InvocationExpressionSyntax)link, call.Method);
            var other = model.GetTypeInfo(given, cancellationToken).Type;
            var root = PlanRoot.Of(other, model.Compilation)?.Kind;
            return (call.Parameters[0].Type, root, null, OperandShape.Open);
        }

        if (call.Argument != ArgumentKind.Sequence)
        {
            return (call.Parameters[0].Type, null, null, OperandShape.Open);
        }

        var expression = LinkSource.Operand((InvocationExpressionSyntax)link, call.Method);
        var type = model.GetTypeInfo(expression, cancellationToken).Type;
        var consumed = call.Method.TypeArguments[0];
        var exact = ElementSpelling.IsSame(model.Compilation, consumed, made);
        return GeneratedArgument(model, expression, type, call, made, cancellationToken)
            ?? (exact
                ? SequenceArgument(model.Compilation, type, call, made)
                : Widened(model.Compilation, type, consumed));
    }

    private static (ITypeSymbol? Type, RootKind? OperandRoot, EmitLocation? OperandLocation, OperandShape Shape)?
        GeneratedArgument(
        SemanticModel model,
        ExpressionSyntax expression,
        ITypeSymbol? type,
        LinqCall call,
        ITypeSymbol made,
        CancellationToken cancellationToken) =>
        PlanRoot.Generated(model, expression, cancellationToken) is { Location: { } at } generated
        && ElementSpelling.IsSame(model.Compilation, generated.Element, made)
        && ElementSpelling.IsSame(model.Compilation, call.Method.TypeArguments[0], made)
            ? (type!.WithNullableAnnotation(NullableAnnotation.None), generated.Kind, at, OperandShape.Open)
            : null;

    private static (ITypeSymbol? Type, RootKind? OperandRoot, EmitLocation? OperandLocation, OperandShape Shape)?
        SequenceArgument(
        Compilation compilation,
        ITypeSymbol? type,
        LinqCall call,
        ITypeSymbol made)
    {
        if (PlanRoot.Of(type, compilation) is { } operand)
        {
            var read = WiderArray.Read(compilation, operand, made);
            if (ElementSpelling.IsSame(compilation, read.Element, made))
            {
                return read == operand
                    ? (type!.WithNullableAnnotation(NullableAnnotation.None), operand.Kind, null, OperandShape.Open)
                    : (compilation.CreateArrayTypeSymbol(made), operand.Kind, null, OperandShape.Open);
            }
        }

        return ElementSpelling.IsSame(compilation, call.Method.TypeArguments[0], made)
            ? (call.Parameters[0].Type, RootKind.Collection, null, ShapeOf(type))
            : null;
    }

    private static OperandShape ShapeOf(ITypeSymbol? operand) => operand switch
    {
        { SpecialType: SpecialType.System_String } => OperandShape.Text,
        { TypeKind: TypeKind.Class or TypeKind.Struct or TypeKind.Array } => OperandShape.Closed,
        _ => OperandShape.Open,
    };

    private static (ITypeSymbol? Type, RootKind? OperandRoot, EmitLocation? OperandLocation, OperandShape Shape)?
        Widened(
        Compilation compilation,
        ITypeSymbol? type,
        ITypeSymbol consumed)
    {
        if (PlanRoot.Of(type, compilation) is not { } operand)
        {
            return null;
        }

        var read = WiderArray.Read(compilation, operand, consumed);
        var own = (type!.WithNullableAnnotation(NullableAnnotation.None), (RootKind?)operand.Kind,
            (EmitLocation?)null, OperandShape.Open);
        if (ElementSpelling.IsSame(compilation, read.Element, consumed))
        {
            return read == operand
                ? own
                : (compilation.CreateArrayTypeSymbol(consumed), operand.Kind, null, OperandShape.Open);
        }

        return operand.Kind == RootKind.List && WiderArray.Widens(compilation, operand.Element, consumed)
            ? own
            : null;
    }

    private static bool IsRead(Compilation compilation, ITypeSymbol read, ITypeSymbol made) =>
        ElementSpelling.IsSame(compilation, read, made) || WiderArray.Widens(compilation, made, read);

    private static ImmutableArray<Stage> Sequenced(PlanRoot root, ImmutableArray<Stage> stages) =>
        root.Collection is null
            ? stages
            : [.. stages.Select(stage => stage.OperandLocation is null
                ? stage
                : stage with { OperandRoot = RootKind.Collection, OperandLocation = null })];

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
        if (plan is not null && UnnamedResult.Of(root, stages, terminal, types) is { } unwritten)
        {
            plan = plan with { TypeParameters = default, Unwritten = unwritten };
        }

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
            types.Text(types.Root),
            new EquatableArray<Stage>(stages),
            terminal,
            new EquatableArray<TypeParameter>(types.Parameters()),
            root.Collection,
            root.Opening,
            root.Location)
        {
            Language = LanguageForms.Of(compilation),
            ThroughSequence = root.ThroughSequence,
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
        PlanTypes? types,
        IReadOnlyList<Stage> stages,
        Terminal terminal)
    {
        if (!terminal.Viewed && stages.All(stage => stage.ArgumentKind == ArgumentKind.Delegate && !stage.Viewed))
        {
            return null;
        }

        var fold = UnitTable.Fold(root, stages, terminal);
        return (types is null ? null : OpenLink(walk, root, types, stages))
            ?? (fold.Accepted
                ? null
                : PlanAttempt.Refuse(fold.Refusal!.Value, FailingLink(walk, fold.FailingLink)));
    }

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

    private static RefusalReason? OpenQuery(ChainWalk walk, ChainPlan plan) =>
        walk.HasClauses && (plan.TypeParameters.Length > 0 || plan.Unwritten is not null)
            ? RefusalReason.QuerySyntax
            : null;

    private static string FailingLink(ChainWalk walk, int index) =>
        index >= 0 && index < walk.Links.Length ? LinkName.Of(walk.Links[index]) : string.Empty;

    // Null for an end that is a terminal; the last link alone is asked, not the chain under it.
    public static PlanAttempt? NoEnd(SemanticModel model, SyntaxNode last, CancellationToken cancellationToken)
    {
        var call = Bound(model, last, cancellationToken);
        if (call?.Terminal is not null)
        {
            return null;
        }

        return call?.Operator is null && Converting(model, last, cancellationToken) is null
            ? PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, LinkName.Of(last))
            : PlanAttempt.Refuse(RefusalReason.NoTerminal, string.Empty);
    }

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
            refusal = NoEnd(model, last, cancellationToken);
            return null;
        }

        if (LinkLocation.Of(model, (InvocationExpressionSyntax)last, cancellationToken) is not { } location)
        {
            refusal = PlanAttempt.Refuse(RefusalReason.LocationNotInterceptable, name);
            return null;
        }

        var bound = Bound(call.Method, kind);
        var made = types.Last;
        if (Spelled(model.Compilation, kind, call, bound, types) is not { } spelled)
        {
            refusal = PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, name);
            return null;
        }

        var source = SpelledSource(call.Method, spelled, bound, types);
        var result = types.Text(call.Method.ReturnType);
        var linq = call.Method.ContainingAssembly.Identity.Version.Major;
        var viewed = bound is not null && !ElementSpelling.IsSame(model.Compilation, bound, made);
        return new Terminal(kind, result, location, Arguments(call, types), source, linq, viewed);
    }

    private static ITypeSymbol? Bound(IMethodSymbol method, TerminalKind kind) =>
        TakesPairs(method, kind) ? Paired(method)
        : method.IsGenericMethod ? method.TypeArguments[0]
        : null;

    private static ITypeSymbol Paired(IMethodSymbol method)
    {
        var sequence = method.ReducedFrom is null ? method.Parameters[0].Type : method.ReceiverType!;
        return ((INamedTypeSymbol)sequence).TypeArguments[0];
    }

    private static bool TakesPairs(IMethodSymbol method, TerminalKind kind) =>
        TerminalForms.Keys(kind) && LinqCall.TakesPairs(method);

    private static bool? Spelled(
        Compilation compilation,
        TerminalKind kind,
        LinqCall call,
        ITypeSymbol? bound,
        PlanTypes types)
    {
        var annotated = Annotates(kind, call) && Annotated(bound, types);
        if (!annotated && !Fits(compilation, call, kind, bound, types))
        {
            return null;
        }

        var spelled = annotated || TerminalForms.SpellsSource(kind)
            || (bound is not null && ElementSpelling.Respelled(types, bound, types.Last) is not null);
        return (annotated || TakesPairs(call.Method, kind)) && !Closed(bound!, types) ? null : spelled;
    }

    private static bool Annotates(TerminalKind kind, LinqCall call)
    {
        var form = TerminalForms.Argument(kind);
        return form == TerminalArgumentForm.Second
            || (TerminalForms.TakesFallback(kind)
                && call.Parameters.Length > FormSignatures.Of(form).Arguments.Count);
    }

    private static bool Annotated(ITypeSymbol? bound, PlanTypes types) =>
        bound is not null
        && types.Text(bound) != types.Text(types.Last)
        && SymbolEqualityComparer.Default.Equals(bound, types.Last);

    private static string? SpelledSource(
        IMethodSymbol method,
        bool spelled,
        ITypeSymbol? bound,
        PlanTypes types)
    {
        if (bound is null || !spelled)
        {
            return null;
        }

        types.Add(bound);
        types.AddRange(method.TypeArguments.Skip(1));
        return types.Text(bound);
    }

    private static bool Closed(ITypeSymbol element, PlanTypes types)
    {
        types.Add(element);
        return types.Parameters().IsEmpty;
    }

    private static bool Fits(
        Compilation compilation,
        LinqCall call,
        TerminalKind kind,
        ITypeSymbol? bound,
        PlanTypes types)
    {
        if (bound is null)
        {
            var sequence = (INamedTypeSymbol)(call.Method.ReducedFrom ?? call.Method).Parameters[0].Type;
            return types.Text(types.Last) == types.Text(sequence.TypeArguments[0]);
        }

        var exact = TerminalForms.Reduces(kind) || TerminalForms.Builds(kind)
            || (TerminalForms.TakesFallback(kind)
                && call.Parameters.Length > FormSignatures.Of(TerminalForms.Argument(kind)).Arguments.Count);
        if (!exact)
        {
            return IsRead(compilation, bound, types.Last);
        }

        return TerminalForms.SpellsSource(kind)
            ? compilation.ClassifyCommonConversion(bound, types.Last).IsIdentity
            : types.Text(bound) == types.Text(types.Last);
    }

    private static EquatableArray<TerminalArgument> Arguments(LinqCall call, PlanTypes types) => EquatableArray.From(
        call.Parameters.Select(parameter => new TerminalArgument(parameter.Name, types.Text(parameter.Type))));
}
