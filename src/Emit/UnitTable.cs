using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

public static class UnitTable
{
    public const int DeadSkipBound = 2;

    public const int BodyBound = 81;

    // Past this many links the tree of the whole chain is not grown: the trees up to each filter answer for it.
    public static UnitState ArrayRoot => Of(UnitKind.ArrayRoot);

    public static UnitState ArrayWhere => Of(UnitKind.ArrayWhere);

    public static UnitState ArraySelect => Of(UnitKind.ArraySelect);

    public static UnitState ArrayWhereSelect => Of(UnitKind.ArrayWhereSelect);

    public static UnitState ArrayIEnumerableWhere => Of(UnitKind.ArrayIEnumerableWhere);

    public static UnitState ArrayIEnumerableWhereSelect => Of(UnitKind.ArrayIEnumerableWhereSelect);

    public static UnitState ListRoot => Of(UnitKind.ListRoot);

    public static UnitState ListWhere => Of(UnitKind.ListWhere);

    public static UnitState ListSelect => Of(UnitKind.ListSelect);

    public static UnitState ListWhereSelect => Of(UnitKind.ListWhereSelect);

    public static UnitState ListIEnumerableWhere => Of(UnitKind.ListIEnumerableWhere);

    public static UnitState ListIEnumerableWhereSelect => Of(UnitKind.ListIEnumerableWhereSelect);

    private static readonly HashSet<UnitKind> OverArrays =
    [
        UnitKind.ArrayWhere, UnitKind.ArraySelect, UnitKind.ArrayWhereSelect, UnitKind.ArrayIEnumerableWhere,
        UnitKind.ArrayIEnumerableWhereSelect, UnitKind.ArrayIEnumerableSelect, UnitKind.ArrayOpaqueSequence,
    ];

    private static readonly UnitInterner Interner = new();

    private static readonly FlatRule Flat = new();

    private static readonly WindowRule Window = new();

    private static readonly SelectWindowRule SelectWindow = new();

    private static readonly EnumerableWhereRule Enumerable = new();

    private static readonly AppendPrependRule Wrapper = new();

    private static readonly SkipTakeRule SkipTake = new();

    private static readonly IteratorSelectRule Glued = new();

    private static readonly ConcatRule Concat = new();

    private static readonly OpaqueRule Opaque = new();

    public static IReadOnlyList<UnitState> States { get; } =
        [.. UnitRows.All.Select(row => Interner.Intern(row.Kind, Flat, null))];

    public static IReadOnlyList<UnitState> CollectionStates { get; } =
        [.. CollectionRows.All.Select(row => Interner.Intern(row.Kind, Flat, null))];

    private static readonly Dictionary<UnitKind, UnitState> ByKind =
        States.Concat(CollectionStates).ToDictionary(state => state.Kind);

    internal static UnitState Of(UnitKind kind) => ByKind[kind];

    internal static UnitState WindowOver(UnitState root) => Interner.Intern(UnitKind.IListSkipTake, Window, root);

    internal static UnitState SelectWindowOver(UnitState root) =>
        Interner.Intern(UnitKind.IListSkipTakeSelect, SelectWindow, root);

    internal static UnitState WhereOver(UnitState source) =>
        Interner.Intern(UnitKind.IEnumerableWhere, Enumerable, source);

    internal static UnitState WhereSelectOver(UnitState source) =>
        Interner.Intern(UnitKind.IEnumerableWhereSelect, Enumerable, source);

    internal static UnitState WrapperOver(UnitState source, bool appending) => Interner.Intern(
        UnitKind.AppendPrepend1, Wrapper, source, new UnitParameter("appending", appending ? 1 : 0));

    internal static UnitState WrapperNOver(UnitState source) =>
        Interner.Intern(UnitKind.AppendPrependN, Wrapper, source);

    internal static UnitState ConcatOver(UnitState source) => Interner.Intern(UnitKind.Concat2, Concat, source);

    internal static UnitState ConcatNOver(UnitState source) => Interner.Intern(UnitKind.ConcatN, Concat, source);

    internal static UnitState SkipTakeOver(UnitState source, bool bounded) =>
        Interner.Intern(UnitKind.IEnumerableSkipTake, SkipTake, source, SkipTakeRule.Parameters(bounded));

    internal static UnitState IteratorSelectOver(UnitState source) =>
        Interner.Intern(UnitKind.IteratorSelect, Glued, source);

    internal static UnitState OpaqueOver(UnitState source) => source.Kind switch
    {
        UnitKind.ArrayOpaqueSequence or UnitKind.ListOpaqueSequence => source,
        UnitKind.OpaqueSequence or UnitKind.IEnumerableSelect => OpaqueOver(source.Source!),
        UnitKind.IEnumerableWhere or UnitKind.IEnumerableWhereSelect => OpaqueOver(source.Source!),
        _ => Interner.Intern(UnitKind.OpaqueSequence, Opaque, source),
    };

    internal static UnitState EnumerableSelectOver(UnitState source) =>
        Interner.Intern(UnitKind.IEnumerableSelect, Opaque, source);

    // What a range from the end gives: the same compiler iterator, which Skip and Take may follow.
    internal static UnitState RangedOver(UnitState source) =>
        Interner.Intern(UnitKind.OpaqueSequence, Opaque, source, new UnitParameter("ranged", 1));

    public static UnitState Start(RootKind root) => root switch
    {
        RootKind.Array => ArrayRoot,
        RootKind.List => ListRoot,
        RootKind.Collection => Of(UnitKind.CollectionRoot),
        RootKind.Listed => Of(UnitKind.IndexedRoot),
        _ => throw new ArgumentOutOfRangeException(nameof(root)),
    };

    internal static UnitState? Viewed(UnitState state) =>
        state.Source is not null || state.Kind == UnitKind.ArrayRoot ? null
        : Of(OverArrays.Contains(state.Kind) ? UnitKind.ArrayOpaqueSequence : UnitKind.ListOpaqueSequence);

    // At a generic site an item or an operand stands on the root or behind an index form, and only one follows it.
    public static int? OpenLink(RootKind root, IEnumerable<Stage> stages)
    {
        var links = stages.ToList();
        var start = Start(root);
        var state = start;
        for (var index = 0; index < links.Count; index++)
        {
            var op = links[index].Operator;
            if (links[index].Viewed || CollectionLinks.Leaves(start, state, op)
                || (index > 0 && Parts(links[index - 1].Operator, op, state)))
            {
                return index;
            }

            if (state.Next(op) is not { } next)
            {
                return null;
            }

            state = next;
        }

        return null;
    }

    private static bool Parts(OperatorKind before, OperatorKind op, UnitState state) =>
        (Adds(before) && !OperatorTraits.Indexed(op)) || (Adds(op) && !IsSequence(state.Kind));

    private static bool IsSequence(UnitKind kind) =>
        kind is UnitKind.ArrayOpaqueSequence or UnitKind.ListOpaqueSequence or UnitKind.OpaqueSequence;

    private static bool Adds(OperatorKind op) =>
        op is OperatorKind.Append or OperatorKind.Prepend or OperatorKind.Concat;

    // What a chain that adds elements does not hold: a range, or more dropped Skips than a body of its own each.
    private static int? Unjoined(RootKind root, List<OperatorKind> links, UnitState state)
    {
        var added = links.FindIndex(Adds);
        var range = links.IndexOf(OperatorKind.TakeRange);
        if (added >= 0 && range >= 0)
        {
            return Math.Max(added, range);
        }

        return (state.HasWrapper || state.OverACollection) && SkipTree.Of(root, links) is null
            ? links.LastIndexOf(OperatorKind.Skip)
            : null;
    }

    public static FoldResult Fold(RootKind root, IEnumerable<Stage> stages, Terminal terminal)
    {
        var links = stages.ToList();
        return terminal.Viewed || links.Exists(stage => stage.Viewed)
            ? WiderRead(root, links, terminal)
            : Fold(root, links.Select(stage => stage.Operator), terminal.Kind);
    }

    // From the link that reads a sequence as one of a wider element on, a chain holds Where and Select alone.
    private static FoldResult WiderRead(RootKind root, List<Stage> links, Terminal terminal)
    {
        var state = Start(root);
        var wider = false;
        var plain = root is RootKind.Array or RootKind.List;
        for (var index = 0; index < links.Count; index++)
        {
            wider |= links[index].Viewed;
            var held = !wider || (plain && links[index].ArgumentKind == ArgumentKind.Delegate);
            if (!held || state.Edge(LinkStep.Of(links[index])) is not { } edge)
            {
                return FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, index);
            }

            state = edge.Next;
        }

        return plain && links.Count > 0 && PlanFold.Read(state, terminal) is { } read
            ? FoldResult.Accept(read)
            : FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, links.Count);
    }

    public static FoldResult Fold(RootKind root, IEnumerable<OperatorKind> operators, TerminalKind terminal)
    {
        var links = operators.ToList();
        var walked = Walk(Start(root), links, terminal);
        return walked.Accepted && Unjoined(root, links, walked.State!) is { } link
            ? FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, link)
            : walked;
    }

    internal static FoldResult Walk(UnitState start, IEnumerable<OperatorKind> operators, TerminalKind terminal)
    {
        List<UnitState> states = [start];
        var index = 0;
        foreach (var op in operators)
        {
            var next = states.SelectMany(state => Continued(state, op)).Distinct().ToList();
            if (next.Contains(null) || states.Exists(state => CollectionLinks.Leaves(start, state, op)))
            {
                return FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, index);
            }

            states = [.. next.OfType<UnitState>()];
            index++;
        }

        return states.Any(state => state.Answer(terminal) is null)
            ? FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, index)
            : FoldResult.Accept(states[0]);
    }

    internal static UnitState? Follow(UnitState start, IEnumerable<LinkStep> steps) =>
        steps.Aggregate((UnitState?)start, (state, step) => state?.Edge(step)?.Next);

    private static IEnumerable<UnitState?> Continued(UnitState state, OperatorKind op) =>
        op == OperatorKind.TakeRange
            ? [state.Next(op), state.Edge(new LinkStep(op, true)) is { } ended ? Settled(ended.Next) : null]
            : [state.Next(op)];

    // A range over a range answers as one, so the states of a walk do not double with every range.
    private static UnitState Settled(UnitState state)
    {
        if (state.Kind != UnitKind.OpaqueSequence || state.Parameters.Length == 0)
        {
            return state;
        }

        var bottom = state.Source!;
        while (bottom.Source is { } source && bottom.Window != bottom)
        {
            bottom = source;
        }

        return RangedOver(bottom);
    }

    // Whether a body for each mix of range forms and dropped Skips would pass the bound.
    internal static bool OverBound(RootKind root, IReadOnlyList<OperatorKind> operators)
    {
        var most = 1;
        var counted = true;
        foreach (var op in operators)
        {
            if (op == OperatorKind.TakeRange)
            {
                most *= counted ? 2 : 3;
                counted = false;
            }

            counted &= !OperatorTraits.Bars(op);
            if (most > BodyBound)
            {
                return true;
            }
        }

        List<(IReadOnlyList<LinkStep> Steps, UnitState State, int Bodies)> plans = [([], Start(root), 1)];
        foreach (var op in operators)
        {
            plans = [.. plans.SelectMany(plan => Planned(plan.Steps, plan.State, plan.Bodies, op))];
        }

        return plans.Sum(plan => (SkipTree.Of(Start(root), plan.Steps)?.Leaves ?? 1) * plan.Bodies) > BodyBound;
    }

    private static IEnumerable<(IReadOnlyList<LinkStep> Steps, UnitState State, int Bodies)> Planned(
        IReadOnlyList<LinkStep> steps,
        UnitState state,
        int bodies,
        OperatorKind op)
    {
        if (state.Next(op) is not { } next)
        {
            yield break;
        }

        yield return ([.. steps, new LinkStep(op)], next, bodies);
        if (op == OperatorKind.TakeRange)
        {
            var step = new LinkStep(op, true);
            var forms = state.CheaplyCounted ? 1 : 2;
            yield return ([.. steps, step], state.Edge(step)!.Value.Next, bodies * forms);
        }
    }
}
