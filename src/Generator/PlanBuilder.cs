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
        var first = model.GetSymbolInfo(walk.Links[0], cancellationToken).Symbol as IMethodSymbol;
        var root = OpenedRoot.Of(model, walk.Root, cancellationToken)
            ?? PlanRoot.At(walk.Root, type, LinqCall.Bind(first), model.Compilation);
        return root is null ? null : WiderArray.Read(model.Compilation, root, first?.TypeArguments.FirstOrDefault());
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

        var (made, consumed) = (types.Last, call.Method.TypeArguments[0]);
        if (LinkArgument(model, link, call, made, cancellationToken) is not { } argument)
        {
            return PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, name);
        }

        var result = call.Method.TypeArguments[call.Method.TypeArguments.Length - 1];
        types.Add(consumed);
        types.Add(argument.Type);
        types.Add(result);
        stages.Add(new Stage(
            op,
            call.Argument,
            types.Text(argument.Type),
            types.Text(result),
            location,
            argument.OperandRoot,
            ElementSpelling.Respelled(types, consumed, made),
            !ElementSpelling.IsSame(model.Compilation, consumed, made)));
        return null;
    }

    private static (ITypeSymbol Type, RootKind? OperandRoot)? LinkArgument(
        SemanticModel model,
        InvocationExpressionSyntax link,
        LinqCall call,
        ITypeSymbol made,
        CancellationToken cancellationToken)
    {
        if (!IsRead(model.Compilation, call.Method.TypeArguments[0], made))
        {
            return null;
        }

        if (call.Argument != ArgumentKind.Sequence)
        {
            return (call.Parameters[0].Type, null);
        }

        var type = model.GetTypeInfo(LinkSource.Operand(link, call.Method), cancellationToken).Type;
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

        var pairs = TerminalForms.Keys(kind) && LinqCall.TakesPairs(call.Method);
        var bound = Bound(call.Method, pairs);
        var made = types.Last;
        if (!Matches(model.Compilation, call, kind, bound, pairs, types))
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

    private static ITypeSymbol? Bound(IMethodSymbol method, bool pairs) =>
        pairs ? ((INamedTypeSymbol)(method.ReducedFrom is null ? method.Parameters[0].Type : method.ReceiverType!))
            .TypeArguments[0]
        : method.IsGenericMethod ? method.TypeArguments[0]
        : null;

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

    private static bool Matches(
        Compilation compilation,
        LinqCall call,
        TerminalKind kind,
        ITypeSymbol? bound,
        bool pairs,
        PlanTypes types) => Fits(compilation, call, kind, bound, types) && (!pairs || Closed(bound!, types));

    // At a generic site the key of a pair element has no name in the generated method: it stays on System.Linq.
    private static bool Closed(ITypeSymbol element, PlanTypes types)
    {
        types.Add(element);
        return types.Parameters().IsEmpty;
    }

    // A terminal that builds, reduces or takes a default value reads the element exactly; the others also wider.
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
