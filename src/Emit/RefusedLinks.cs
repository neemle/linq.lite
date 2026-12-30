using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// The link from which a chain stays System.Linq's: a converted source, or a walk without the links' locals.
internal static class RefusedLinks
{
    private static readonly HashSet<OperatorKind> Holding =
    [
        OperatorKind.Zip, OperatorKind.ZipSelector, OperatorKind.Zip3, OperatorKind.Chunk, OperatorKind.SelectMany,
        OperatorKind.SelectManyIndexed, OperatorKind.SelectManyResult, OperatorKind.SelectManyResultIndexed,
        OperatorKind.Distinct, OperatorKind.DistinctComparer, OperatorKind.DistinctBy, OperatorKind.Join,
        OperatorKind.LeftJoin, OperatorKind.GroupJoin, OperatorKind.RightJoin,
    ];

    private static readonly HashSet<OperatorKind> BesideAConversion =
    [
        OperatorKind.Where, OperatorKind.WhereIndexed, OperatorKind.Select, OperatorKind.SelectIndexed,
        OperatorKind.Skip, OperatorKind.Take, OperatorKind.TakeWhile, OperatorKind.TakeWhileIndexed,
        OperatorKind.SkipWhile, OperatorKind.SkipWhileIndexed, OperatorKind.Index, OperatorKind.Cast,
        OperatorKind.OfType,
    ];

    private static readonly HashSet<OperatorKind> LocalFree =
        [OperatorKind.Where, OperatorKind.Select, OperatorKind.Cast, OperatorKind.OfType];

    private static readonly HashSet<TerminalKind> Asked =
    [
        TerminalKind.Contains, TerminalKind.First, TerminalKind.FirstOrDefault, TerminalKind.Any,
        TerminalKind.ElementAt, TerminalKind.ElementAtOrDefault,
    ];

    public static int? Of(RootKind root, List<OperatorKind> links, UnitState state, TerminalKind terminal) =>
        (DefaultedChoice.Alone(root, links) ? 0 : (int?)null)
        ?? GroupedLinks.Refused(links) ?? GatheredLinks.Refused(links, terminal) ?? Trailing(links) ?? Flushed(links)
        ?? Unshared(root, links, terminal) ?? Uncut(root, links, state);

    public static bool Adds(OperatorKind op) =>
        op is OperatorKind.Append or OperatorKind.Prepend or OperatorKind.Concat;

    private static bool Zips(OperatorKind op) =>
        op is OperatorKind.Zip or OperatorKind.ZipSelector or OperatorKind.Zip3;

    private static bool Counts(OperatorKind op) => op is OperatorKind.Skip or OperatorKind.SkipLast
        or OperatorKind.Take or OperatorKind.TakeLast or OperatorKind.TakeRange or OperatorKind.FannedTake;

    // Behind Reverse no link is read; behind DefaultIfEmpty a where or a select is.
    private static int? Trailing(List<OperatorKind> links)
    {
        var composed = links.FindIndex(op => op is OperatorKind.DefaultIfEmpty
            or OperatorKind.DefaultIfEmptyValue or OperatorKind.Reverse);
        if (composed < 0)
        {
            return null;
        }

        var reversed = links[composed] == OperatorKind.Reverse;
        var other = links.FindIndex(
            composed + 1, op => reversed || op is not (OperatorKind.Where or OperatorKind.Select));
        return other >= 0 ? other : null;
    }

    private static int? Flushed(List<OperatorKind> links)
    {
        var chunk = links.LastIndexOf(OperatorKind.Chunk);
        var zip = links.FindIndex(Zips);
        return zip >= 0 && chunk > zip ? chunk : null;
    }

    private static int? Unshared(RootKind root, List<OperatorKind> links, TerminalKind terminal) =>
        BesideAUnion(root, links, terminal)
        ?? Compared(links, terminal)
        ?? Converted(links, terminal)
        ?? RightJoinForm.Refused(links)
        ?? BesideAZip(root, links)
        ?? BesideASecond(links);

    private static int? Uncut(RootKind root, List<OperatorKind> links, UnitState state) =>
        RangedBehindLater(links)
        ?? CountedBehindFanned(links)
        ?? AddedBehindHeld(links)
        ?? SecondZip(links)
        ?? RangedAndAdded(links)
        ?? OrderedBehindWalked(links)
        ?? Unskipped(root, links, state);

    private static int? Converted(List<OperatorKind> links, TerminalKind terminal)
    {
        var converting = links.FindIndex(OperatorTraits.Converts);
        if (converting < 0)
        {
            return null;
        }

        var other = links.FindIndex(op => !BesideAConversion.Contains(op));
        return other >= 0 ? System.Math.Max(other, converting)
            : terminal == TerminalKind.SequenceEqual ? converting
            : null;
    }

    private static int? OrderedBehindWalked(List<OperatorKind> links)
    {
        var ordered = links.FindIndex(OperatorTraits.Orders);
        return ordered > 0 && !links.Take(ordered).All(op => LocalFree.Contains(op) || GroupForm.Is(op))
            ? ordered
            : null;
    }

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

    private static bool MayHandOnAnEmptyArray(OperatorKind op, int at) =>
        op is OperatorKind.Take or OperatorKind.TakeRange or OperatorKind.TakeLast or OperatorKind.FannedTake
        || (at > 0 && op is OperatorKind.Skip or OperatorKind.SkipLast);
}
