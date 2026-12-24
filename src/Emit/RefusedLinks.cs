using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// The link from which a chain the state walk accepts stays System.Linq's: the walk cannot keep its effects there.
internal static class RefusedLinks
{
    // A link that holds an enumerator, a set or a table, none of which a part runs.
    private static readonly HashSet<OperatorKind> Holding =
    [
        OperatorKind.Zip, OperatorKind.ZipSelector, OperatorKind.Zip3, OperatorKind.Chunk, OperatorKind.SelectMany,
        OperatorKind.SelectManyIndexed, OperatorKind.SelectManyResult, OperatorKind.SelectManyResultIndexed,
        OperatorKind.Distinct, OperatorKind.DistinctComparer, OperatorKind.DistinctBy, OperatorKind.Join,
        OperatorKind.LeftJoin, OperatorKind.GroupJoin,
    ];

    // Union answers these by asking each sequence on its own.
    private static readonly HashSet<TerminalKind> Asked =
    [
        TerminalKind.Contains, TerminalKind.First, TerminalKind.FirstOrDefault, TerminalKind.Any,
        TerminalKind.ElementAt, TerminalKind.ElementAtOrDefault,
    ];

    public static int? Of(RootKind root, List<OperatorKind> links, UnitState state, TerminalKind terminal) =>
        Trailing(links) ?? Flushed(links) ?? Unshared(root, links, terminal) ?? Uncut(root, links, state);

    public static bool Adds(OperatorKind op) =>
        op is OperatorKind.Append or OperatorKind.Prepend or OperatorKind.Concat;

    private static bool Zips(OperatorKind op) =>
        op is OperatorKind.Zip or OperatorKind.ZipSelector or OperatorKind.Zip3;

    private static bool Counts(OperatorKind op) => op is OperatorKind.Skip or OperatorKind.SkipLast
        or OperatorKind.Take or OperatorKind.TakeLast or OperatorKind.TakeRange;

    // DefaultIfEmpty and Reverse are read only where the terminal follows them.
    private static int? Trailing(List<OperatorKind> links)
    {
        var composed = links.FindIndex(op => op is OperatorKind.DefaultIfEmpty
            or OperatorKind.DefaultIfEmptyValue or OperatorKind.Reverse);
        return composed >= 0 && composed < links.Count - 1 ? composed + 1 : null;
    }

    // Zip disposes its cursors before Chunk gives its last, short chunk; the walk would dispose them after it.
    private static int? Flushed(List<OperatorKind> links)
    {
        var chunk = links.LastIndexOf(OperatorKind.Chunk);
        var zip = links.FindIndex(Zips);
        return zip >= 0 && chunk > zip ? chunk : null;
    }

    // Links that read a second sequence, or whose Contains only a run-time test could answer.
    private static int? Unshared(RootKind root, List<OperatorKind> links, TerminalKind terminal) =>
        BesideAUnion(root, links, terminal)
        ?? Compared(links, terminal)
        ?? BesideAZip(root, links)
        ?? BesideASecond(links);

    // Counts, additions and second cursors in an order the walk cannot keep.
    private static int? Uncut(RootKind root, List<OperatorKind> links, UnitState state) =>
        RangedBehindLater(links)
        ?? CountedBehindFanned(links)
        ?? AddedBehindHeld(links)
        ?? SecondZip(links)
        ?? RangedAndAdded(links)
        ?? Unskipped(root, links, state);

    // With a comparer only a run-time test tells whether Contains is the source's answer or a walk of the set.
    private static int? Compared(List<OperatorKind> links, TerminalKind terminal)
    {
        var compared = links.LastIndexOf(OperatorKind.DistinctComparer);
        return terminal == TerminalKind.Contains && compared >= 0
            && links.Skip(compared + 1).All(op => op == OperatorKind.Distinct) ? compared : null;
    }

    private static int? RangedBehindLater(List<OperatorKind> links)
    {
        var later = links.FindIndex(OperatorTraits.Later);
        var range = links.IndexOf(OperatorKind.TakeRange);
        return later >= 0 && range >= 0 ? System.Math.Max(later, range) : null;
    }

    private static int? CountedBehindFanned(List<OperatorKind> links)
    {
        var fanned = links.FindIndex(op => op is OperatorKind.SelectMany or OperatorKind.SelectManyIndexed
            or OperatorKind.SelectManyResult or OperatorKind.SelectManyResultIndexed or OperatorKind.Join
            or OperatorKind.LeftJoin or OperatorKind.Chunk);
        if (fanned < 0)
        {
            return null;
        }

        var counted = links.FindIndex(fanned, op => op is OperatorKind.Skip or OperatorKind.Take);
        return counted >= 0 ? counted : null;
    }

    private static int? AddedBehindHeld(List<OperatorKind> links)
    {
        var held = links.FindIndex(Holding.Contains);
        if (held < 0)
        {
            return null;
        }

        var joined = links.FindIndex(held, Adds);
        return joined >= 0 ? joined : null;
    }

    private static int? SecondZip(List<OperatorKind> links)
    {
        var zipped = links.FindLastIndex(Zips);
        return zipped > links.FindIndex(Zips) ? zipped : null;
    }

    private static int? RangedAndAdded(List<OperatorKind> links)
    {
        var added = links.FindIndex(Adds);
        var range = links.IndexOf(OperatorKind.TakeRange);
        return added >= 0 && range >= 0 ? System.Math.Max(added, range) : null;
    }

    private static int? Unskipped(RootKind root, List<OperatorKind> links, UnitState state) =>
        (state.HasWrapper || state.OverACollection) && SkipTree.Of(root, links) is null
            ? links.LastIndexOf(OperatorKind.Skip)
            : null;

    // The second sequence is walked behind the walk of an array or a list, so no count stands in front of it and only
    // Where and Select behind UnionBy.
    private static int? BesideAUnion(RootKind root, List<OperatorKind> links, TerminalKind terminal)
    {
        var at = links.FindIndex(op => op is OperatorKind.Union or OperatorKind.UnionBy);
        if (at < 0)
        {
            return null;
        }

        var behind = links.FindIndex(at + 1, op => !Trails(links[at], op));
        return behind >= 0 ? behind
            : UnitesInTheWalk(root, links, at, terminal) ? null
            : at;
    }

    private static bool Trails(OperatorKind union, OperatorKind op) =>
        union == OperatorKind.UnionBy && op is OperatorKind.Where or OperatorKind.Select;

    private static bool UnitesInTheWalk(RootKind root, List<OperatorKind> links, int at, TerminalKind terminal)
    {
        var own = links[at] == OperatorKind.Union && Asked.Contains(terminal);
        var ahead = links.Take(at).Any(op => Zips(op) || Counts(op));
        return !own && !ahead && root is RootKind.Array or RootKind.List;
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
            : added >= 0 ? System.Math.Max(added, last)
            : null;
    }

    // A first Skip hands on an iterator over an array; a later one, and every Take, may hand on the empty array.
    private static bool MayHandOnAnEmptyArray(OperatorKind op, int at) =>
        op is OperatorKind.Take or OperatorKind.TakeRange or OperatorKind.TakeLast
        || (at > 0 && op is OperatorKind.Skip or OperatorKind.SkipLast);
}
