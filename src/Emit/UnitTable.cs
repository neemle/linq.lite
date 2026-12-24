using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

public static class UnitTable
{
    public const int DeadSkipBound = 2;

    public const int BodyBound = 81;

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

    internal static UnitState DefaultedOver(UnitState source) =>
        Interner.Intern(UnitKind.DefaultedSequence, Composed, source);

    internal static UnitState ReversedOver(UnitState source) =>
        Interner.Intern(UnitKind.ReversedSequence, Composed, source);

    internal static UnitState SelectedOver(UnitState source) => source.Kind switch
    {
        UnitKind.SelectManySequence => Interner.Intern(UnitKind.SelectManySelect, Walked, source.Source!),
        UnitKind.DistinctSequence => Interner.Intern(UnitKind.DistinctSelect, Walked, source.Source!),
        _ => source,
    };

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
        state.Kind == UnitKind.ArrayRoot ? null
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
                || (index > 0 && Parts(links[index - 1].Operator, op, state)))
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

    private static bool Parts(OperatorKind before, OperatorKind op, UnitState state) =>
        (Adds(before) && !OperatorTraits.Indexed(op)) || (Adds(op) && !IsSequence(state.Kind));

    private static bool IsSequence(UnitKind kind) =>
        kind is UnitKind.ArrayOpaqueSequence or UnitKind.ListOpaqueSequence or UnitKind.OpaqueSequence;

    private static bool Adds(OperatorKind op) =>
        op is OperatorKind.Append or OperatorKind.Prepend or OperatorKind.Concat;

    // DefaultIfEmpty and Reverse are read only where the terminal follows them.
    private static int? Trailing(List<OperatorKind> links)
    {
        var composed = links.FindIndex(op => op is OperatorKind.DefaultIfEmpty
            or OperatorKind.DefaultIfEmptyValue or OperatorKind.Reverse);
        return composed >= 0 && composed < links.Count - 1 ? composed + 1 : Flushed(links);
    }

    // Zip disposes its cursors before Chunk gives its last, short chunk; the walk would dispose them after it.
    private static int? Flushed(List<OperatorKind> links)
    {
        var chunk = links.LastIndexOf(OperatorKind.Chunk);
        var zip = links.FindIndex(Zips);
        return zip >= 0 && chunk > zip ? chunk : null;
    }

    private static bool Zips(OperatorKind op) =>
        op is OperatorKind.Zip or OperatorKind.ZipSelector or OperatorKind.Zip3;

    private static bool Counts(OperatorKind op) => op is OperatorKind.Skip or OperatorKind.SkipLast
        or OperatorKind.Take or OperatorKind.TakeLast or OperatorKind.TakeRange;

    // A link that holds an enumerator, a set or a table, none of which a part runs.
    private static bool Holding(OperatorKind op) => Zips(op) || op is OperatorKind.SelectMany or OperatorKind.Chunk
        or OperatorKind.SelectManyIndexed or OperatorKind.SelectManyResult or OperatorKind.SelectManyResultIndexed
        or OperatorKind.Distinct or OperatorKind.DistinctComparer or OperatorKind.DistinctBy or OperatorKind.Join
        or OperatorKind.LeftJoin or OperatorKind.GroupJoin;

    private static int? Unjoined(RootKind root, List<OperatorKind> links, UnitState state, TerminalKind terminal)
    {
        if (BesideAUnion(root, links, terminal) is { } united)
        {
            return united;
        }

        // With a comparer only a run-time test tells whether Contains is the source's answer or a walk of the set.
        var compared = links.LastIndexOf(OperatorKind.DistinctComparer);
        if (terminal == TerminalKind.Contains && compared >= 0
            && links.Skip(compared + 1).All(op => op == OperatorKind.Distinct))
        {
            return compared;
        }

        var added = links.FindIndex(Adds);
        var range = links.IndexOf(OperatorKind.TakeRange);
        if (BesideAZip(root, links) is { } zip)
        {
            return zip;
        }

        if (BesideASecond(links) is { } beside)
        {
            return beside;
        }

        var later = links.FindIndex(OperatorTraits.Later);
        if (later >= 0 && range >= 0)
        {
            return Math.Max(later, range);
        }

        var fanned = links.FindIndex(op => op is OperatorKind.SelectMany or OperatorKind.SelectManyIndexed
            or OperatorKind.SelectManyResult or OperatorKind.SelectManyResultIndexed or OperatorKind.Join
            or OperatorKind.LeftJoin or OperatorKind.Chunk);
        if (fanned >= 0 && links.FindIndex(fanned, op => op is OperatorKind.Skip or OperatorKind.Take) is var counted
            && counted >= 0)
        {
            return counted;
        }

        var held = links.FindIndex(Holding);
        if (held >= 0 && links.FindIndex(held, Adds) is var joined && joined >= 0)
        {
            return joined;
        }

        var zipped = links.FindLastIndex(Zips);
        if (zipped > links.FindIndex(Zips))
        {
            return zipped;
        }

        if (added >= 0 && range >= 0)
        {
            return Math.Max(added, range);
        }

        return (state.HasWrapper || state.OverACollection) && SkipTree.Of(root, links) is null
            ? links.LastIndexOf(OperatorKind.Skip)
            : null;
    }

    // The second sequence is walked behind the walk of an array or a list, so no count stands in front of it and only
    // Where and Select behind UnionBy. Union asks each sequence on its own for a first or a contained element.
    private static int? BesideAUnion(RootKind root, List<OperatorKind> links, TerminalKind terminal)
    {
        var at = links.FindIndex(op => op is OperatorKind.Union or OperatorKind.UnionBy);
        if (at < 0)
        {
            return null;
        }

        var keyed = links[at] == OperatorKind.UnionBy;
        var behind = links.FindIndex(at + 1, op => !keyed || op is not (OperatorKind.Where or OperatorKind.Select));
        var own = !keyed && terminal is TerminalKind.Contains or TerminalKind.First or TerminalKind.FirstOrDefault
            or TerminalKind.Any or TerminalKind.ElementAt or TerminalKind.ElementAtOrDefault;
        var ahead = links.Take(at).Any(op => Zips(op) || Counts(op));
        return behind >= 0 ? behind
            : own || ahead || root is not (RootKind.Array or RootKind.List) ? at
            : null;
    }

    // Only over an array or a list do the enumerators of a Zip open, read and close in ZipIterator's order, and no
    // further so behind SelectMany, whose inner enumerator the walk closes first.
    private static int? BesideAZip(RootKind root, List<OperatorKind> links)
    {
        var at = links.FindIndex(Zips);
        if (at < 0)
        {
            return null;
        }

        var ahead = links.Take(at).Any(op => Counts(op) || op is OperatorKind.SelectMany
            or OperatorKind.SelectManyIndexed or OperatorKind.SelectManyResult or OperatorKind.SelectManyResultIndexed);
        return ahead || root is not (RootKind.Array or RootKind.List) ? at : null;
    }

    // A second sequence is read even where a count before it hands on an empty array, and no part runs its own set
    // or cursor.
    private static int? BesideASecond(List<OperatorKind> links)
    {
        var last = links.FindLastIndex(op => OperatorTraits.ReadsASecond(op) || Zips(op));
        if (last < 0)
        {
            return null;
        }

        var added = links.FindIndex(Adds);
        return links.Take(last).Where(MayHandOnAnEmptyArray).Any() ? last
            : added >= 0 ? Math.Max(added, last)
            : null;
    }

    // A first Skip hands on an iterator over an array; a later one, and every Take, may hand on the empty array.
    private static bool MayHandOnAnEmptyArray(OperatorKind op, int at) =>
        op is OperatorKind.Take or OperatorKind.TakeRange or OperatorKind.TakeLast
        || (at > 0 && op is OperatorKind.Skip or OperatorKind.SkipLast);

    public static FoldResult Fold(RootKind root, IEnumerable<Stage> stages, Terminal terminal)
    {
        var links = stages.ToList();
        return terminal.Viewed || links.Exists(stage => stage.Viewed)
            ? WiderRead(root, links, terminal)
            : Fold(root, links.Select(stage => stage.Operator), terminal.Kind);
    }

    private static FoldResult WiderRead(RootKind root, List<Stage> links, Terminal terminal)
    {
        var state = Start(root);
        var wider = false;
        var plain = IsPlain(root, links);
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

        if (!plain || links.Count == 0 || PlanFold.Read(state, terminal) is not { } read)
        {
            return FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, links.Count);
        }

        return SkipTree.Of(Start(root), [.. links.Select(LinkStep.Of)]) is null
            ? FoldResult.Refuse(
                RefusalReason.LinkOutsideUnitTable, links.FindLastIndex(link => link.Operator == OperatorKind.Skip))
            : FoldResult.Accept(read);
    }

    private static bool IsPlain(RootKind root, List<Stage> links) => root is RootKind.Array or RootKind.List
        && links.TakeWhile(link => !link.Viewed)
            .All(link => link.ArgumentKind is ArgumentKind.Delegate or ArgumentKind.Count);

    public static FoldResult Fold(RootKind root, IEnumerable<OperatorKind> operators, TerminalKind terminal)
    {
        var links = operators.ToList();
        var walked = Walk(Start(root), links, terminal);
        return walked.Accepted && (Trailing(links) ?? Unjoined(root, links, walked.State!, terminal)) is { } link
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
