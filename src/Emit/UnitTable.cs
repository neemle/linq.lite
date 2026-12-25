using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// The state table: a join reads a derived array as the wider one; LostLink finds a skip path no plan holds.
public static class UnitTable
{
    public const int DeadSkipBound = 2;

    public const int BodyBound = 81;

    private const int StateBudget = 256;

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

    private static readonly WalkedIteratorRule Walked = new();

    private static readonly ComposedRule Composed = new();

    private static readonly OrderRule Order = new();

    private static readonly RangeRule Range = new();

    private static readonly RepeatRule Repeat = new();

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

    internal static UnitState DistinctOver(UnitState source) =>
        Interner.Intern(UnitKind.DistinctSequence, Walked, source);

    internal static UnitState SelectManyOver(UnitState source) =>
        Interner.Intern(UnitKind.SelectManySequence, Walked, source);

    internal static UnitState GroupedOver(UnitState source) =>
        Interner.Intern(UnitKind.GroupedSequence, Walked, source);

    internal static UnitState TakenOver(UnitState source) =>
        Interner.Intern(UnitKind.TakenSequence, Walked, source);

    internal static UnitState DefaultedOver(UnitState source) =>
        Interner.Intern(UnitKind.DefaultedSequence, Composed, source);

    internal static UnitState ReversedOver(UnitState source) =>
        Interner.Intern(UnitKind.ReversedSequence, Composed, source);

    internal static UnitState OrderedOver(UnitState source, int phase, int keys) =>
        Interner.Intern(UnitKind.Ordered, Order, source, OrderRule.InPhase(phase), OrderRule.Keyed(keys));

    internal static UnitState SelectedOver(UnitState source) => source.Kind switch
    {
        UnitKind.SelectManySequence => Interner.Intern(UnitKind.SelectManySelect, Walked, source.Source!),
        UnitKind.DistinctSequence => Interner.Intern(UnitKind.DistinctSelect, Walked, source.Source!),
        _ => source,
    };

    internal static UnitState RangedOver(UnitState source) =>
        Interner.Intern(UnitKind.OpaqueSequence, Opaque, source, new UnitParameter("ranged", 1));

    internal static UnitState RangeRoot => Interner.Intern(UnitKind.RangeRoot, Range, null);

    internal static UnitState RepeatRoot => Interner.Intern(UnitKind.RepeatRoot, Repeat, null);

    internal static UnitState RangeSelect => Interner.Intern(UnitKind.RangeSelect, Range, null);

    public static UnitState Start(RootKind root) => root switch
    {
        RootKind.Array => ArrayRoot,
        RootKind.List => ListRoot,
        RootKind.Range => RangeRoot,
        RootKind.Repeat => RepeatRoot,
        RootKind.Collection => Of(UnitKind.CollectionRoot),
        RootKind.Listed => Of(UnitKind.IndexedRoot),
        _ => throw new ArgumentOutOfRangeException(nameof(root)),
    };

    internal static UnitState? Viewed(UnitState state) =>
        state.Kind is UnitKind.ArrayRoot or UnitKind.Ordered or UnitKind.ReversedSequence ? null
        : state.Source is not null ? OpaqueOver(state)
        : Of(OverArrays.Contains(state.Kind) ? UnitKind.ArrayOpaqueSequence : UnitKind.ListOpaqueSequence);

    public static int? OpenLink(RootKind root, IEnumerable<Stage> stages)
    {
        var links = stages.ToList();
        var start = Start(root);
        var state = start;
        for (var index = 0; index < links.Count; index++)
        {
            var op = links[index].Operator;
            if (links[index].Viewed || CollectionLinks.Leaves(start, state, op)
                || (index > 0 && Parts(links, index, state)))
            {
                return index;
            }

            if (OperatorTraits.Later(op))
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

    private static bool Parts(List<Stage> links, int index, UnitState state) =>
        (RefusedLinks.Adds(links[index - 1].Operator) && !OperatorTraits.Indexed(links[index].Operator))
        || (RefusedLinks.Adds(links[index].Operator) && !IsSequence(state.Kind) && !Ends(links, index));

    private static bool Ends(List<Stage> links, int index) =>
        links[index].Operator != OperatorKind.Concat
        && links.Take(index).All(link => link.Operator is OperatorKind.Where or OperatorKind.Select);

    private static bool IsSequence(UnitKind kind) =>
        kind is UnitKind.ArrayOpaqueSequence or UnitKind.ListOpaqueSequence or UnitKind.OpaqueSequence;

    public static FoldResult Fold(RootKind root, IEnumerable<Stage> stages, Terminal terminal)
    {
        var links = stages.ToList();
        return (terminal.Viewed || links.Exists(stage => stage.Viewed)) && !IsWiderJoin(root, links, terminal)
            ? WiderRead(root, links, terminal)
            : Fold(root, links.Select(stage => stage.Operator), terminal.Kind);
    }

    private static bool IsWiderJoin(RootKind root, List<Stage> links, Terminal terminal) =>
        root == RootKind.List
        && links.Count == 1
        && RefusedLinks.Adds(links[0].Operator)
        && links[0].OperandRoot != RootKind.Collection
        && !terminal.Viewed
        && terminal.Kind is TerminalKind.Count or TerminalKind.ToList;

    private static FoldResult WiderRead(RootKind root, List<Stage> links, Terminal terminal)
    {
        var state = Start(root);
        var wider = false;
        var plain = IsPlain(root, links);
        for (var index = 0; index < links.Count; index++)
        {
            wider |= links[index].Viewed;
            if (!IsHeld(links[index], wider, plain) || state.Edge(LinkStep.Of(links[index])) is not { } edge)
            {
                return FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, index);
            }

            state = edge.Next;
        }

        if (!plain || Unread(root, links, terminal) || PlanFold.Read(state, terminal) is not { } read)
        {
            return FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, links.Count);
        }

        return SkipTree.Of(Start(root), [.. links.Select(LinkStep.Of)]) is null
            ? FoldResult.Refuse(
                RefusalReason.LinkOutsideUnitTable, links.FindLastIndex(link => link.Operator == OperatorKind.Skip))
            : FoldResult.Accept(read);
    }

    private static bool IsHeld(Stage link, bool wider, bool plain) => !OperatorTraits.Converts(link.Operator)
        && (!wider || (plain && link.ArgumentKind == ArgumentKind.Delegate));

    private static bool Unread(RootKind root, List<Stage> links, Terminal terminal) =>
        links.Count == 0 && (root != RootKind.List || TerminalForms.CountsFromEnd(terminal));

    private static bool IsPlain(RootKind root, List<Stage> links) => root is RootKind.Array or RootKind.List
        && links.TakeWhile(link => !link.Viewed)
            .All(link => link.ArgumentKind is ArgumentKind.Delegate or ArgumentKind.Count);

    public static FoldResult Fold(RootKind root, IEnumerable<OperatorKind> operators, TerminalKind terminal)
    {
        var links = operators.ToList();
        var walked = Walk(Start(root), links, terminal);
        var refused = !walked.Accepted ? null
            : RefusedLinks.Of(root, links, walked.State!, terminal)
                ?? (AnsweredWithoutItsSkips(root, links, terminal) ? null : links.LastIndexOf(OperatorKind.Skip));
        return refused is { } link ? FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, link) : walked;
    }

    private static bool AnsweredWithoutItsSkips(RootKind root, List<OperatorKind> links, TerminalKind terminal)
    {
        List<UnitState> states = [Start(root)];
        foreach (var op in links)
        {
            states = Alike(states.SelectMany(state => Reached(state, op)));
            if (states.Count > StateBudget)
            {
                return false;
            }
        }

        return states.All(state => state.Answer(terminal) is not null);
    }

    internal static int? LostLink(RootKind root, IEnumerable<OperatorKind> operators)
    {
        var whole = Start(root);
        List<UnitState> states = [whole];
        var index = 0;
        foreach (var op in operators)
        {
            if (whole.Edge(new LinkStep(op)) is not { } edge)
            {
                return null;
            }

            if (states.Count > StateBudget || states.Exists(state => state.Edge(new LinkStep(op)) is null))
            {
                return index;
            }

            states = Alike(states.SelectMany(state => Reached(state, op)));
            whole = edge.Next;
            index++;
        }

        return null;
    }

    // One state of each that answers and links alike: kept as they come, they double at every Skip that can be dropped.
    private static List<UnitState> Alike(IEnumerable<UnitState> states) =>
    [
        .. states.DistinctBy(state =>
            (SkipForms.Settled(state), state.Wrappable, state.HasWrapper, state.BehindAnIndex)),
    ];

    private static IEnumerable<UnitState> Reached(UnitState state, OperatorKind op)
    {
        if (op == OperatorKind.TakeRange)
        {
            return After([state], op).OfType<UnitState>();
        }

        return state.Edge(new LinkStep(op)) is not { } edge ? []
            : op == OperatorKind.Skip && edge.SplitsAnswers ? [edge.Next, state]
            : [edge.Next];
    }

    internal static FoldResult Walk(UnitState start, IEnumerable<OperatorKind> operators, TerminalKind terminal)
    {
        List<UnitState> states = [start];
        var index = 0;
        foreach (var op in operators)
        {
            var next = After(states, op);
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

    internal static List<UnitState?> After(IEnumerable<UnitState> states, OperatorKind op) =>
        [.. states.SelectMany(state => Continued(state, op)).Distinct()];

    private static IEnumerable<UnitState?> Continued(UnitState state, OperatorKind op) =>
        op == OperatorKind.TakeRange
            ? [state.Next(op), state.Edge(new LinkStep(op, true)) is { } ended ? Settled(ended.Next) : null]
            : [state.Edge(new LinkStep(op))?.Next];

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
