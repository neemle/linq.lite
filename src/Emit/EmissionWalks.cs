using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

internal static class EmissionWalks
{
    private static readonly WalkForm[] Looped =
        [WalkForm.Array, WalkForm.Span, WalkForm.Index, WalkForm.Enumerator, WalkForm.LiveIndex];
    private static readonly WalkForm[] Stopped =
        [WalkForm.Array, WalkForm.Span, WalkForm.Enumerator, WalkForm.LiveIndex];
    private static readonly WalkForm[] Asked = [.. Looped, WalkForm.CountOnly];
    private static readonly WalkForm[] Counting = [WalkForm.Array, WalkForm.CountOnly];
    private static readonly WalkForm[] Sliced = [WalkForm.Array, WalkForm.Span];
    private static readonly WalkForm[] Backward = [WalkForm.Array, WalkForm.Span];
    private static readonly WalkForm[] Endpoint = [WalkForm.Array, WalkForm.Index];
    private static readonly WalkForm[] Sized = [WalkForm.Array, WalkForm.CountOnly];
    private static readonly WalkForm[] Matched = [WalkForm.Array, WalkForm.Enumerator, WalkForm.LiveIndex];
    private static readonly WalkForm[] Kept = [WalkForm.Array, WalkForm.Enumerator];
    private static readonly WalkForm[] Grown = [WalkForm.Array, WalkForm.Enumerator];

    private static readonly Dictionary<TerminalEmission, WalkForm[]> Supported = new()
    {
        { TerminalEmission.FusedCount, Looped },
        { TerminalEmission.FusedSum, Looped },
        { TerminalEmission.FusedToList, Looped },
        { TerminalEmission.FusedCountPredicate, Looped },
        { TerminalEmission.FusedAnyPredicate, Looped },
        { TerminalEmission.FusedAllPredicate, Looped },
        { TerminalEmission.AnyCheapLength, Sized },
        { TerminalEmission.AnyFirstPass, Stopped },
        { TerminalEmission.FirstFound, Looped },
        { TerminalEmission.FirstOrDefaultFound, Looped },
        { TerminalEmission.LastFromEnd, Backward },
        { TerminalEmission.LastOrDefaultFromEnd, Backward },
        { TerminalEmission.LastAtEnd, Endpoint },
        { TerminalEmission.LastOrDefaultAtEnd, Endpoint },
        { TerminalEmission.LastFullScan, Looped },
        { TerminalEmission.LastOrDefaultFullScan, Looped },
        { TerminalEmission.FirstMatch, Matched },
        { TerminalEmission.FirstOrDefaultMatch, Matched },
        { TerminalEmission.LastMatch, Matched },
        { TerminalEmission.LastOrDefaultMatch, Matched },
        { TerminalEmission.SingleElement, Matched },
        { TerminalEmission.SingleOrDefaultElement, Matched },
        { TerminalEmission.SingleMatch, Matched },
        { TerminalEmission.SingleOrDefaultMatch, Matched },
        { TerminalEmission.ElementAtIndexed, Endpoint },
        { TerminalEmission.ElementAtOrDefaultIndexed, Endpoint },
        { TerminalEmission.ElementAtCounted, Stopped },
        { TerminalEmission.ElementAtOrDefaultCounted, Stopped },
        { TerminalEmission.ContainsValue, Looped },
        { TerminalEmission.FusedToArray, Looped },
        { TerminalEmission.FusedMin, Matched },
        { TerminalEmission.FusedMax, Matched },
        { TerminalEmission.FusedAggregate, Matched },
        { TerminalEmission.FusedAggregateSeed, Matched },
        { TerminalEmission.FusedAggregateSelector, Matched },
        { TerminalEmission.WindowCount, Counting },
        { TerminalEmission.WindowSingle, Endpoint },
        { TerminalEmission.WindowSingleOrDefault, Endpoint },
        { TerminalEmission.WindowLastMatch, Endpoint },
        { TerminalEmission.WindowLastOrDefaultMatch, Endpoint },
        { TerminalEmission.WindowToList, Sliced },
        { TerminalEmission.WindowToArray, Sliced },
        { TerminalEmission.WindowContains, Sliced },
        { TerminalEmission.MappedWindowCount, Endpoint },
        { TerminalEmission.MappedWindowToList, Endpoint },
        { TerminalEmission.MappedWindowToArray, Endpoint },
        { TerminalEmission.MappedWindowContains, Endpoint },
        { TerminalEmission.WrappedCount, Counting },
        { TerminalEmission.WrappedCountOver, Asked },
        { TerminalEmission.WrappedSum, Looped },
        { TerminalEmission.WrappedToList, Sliced },
        { TerminalEmission.WrappedToListCounted, Looped },
        { TerminalEmission.WrappedToListBuffered, Looped },
        { TerminalEmission.WrappedToListFilled, Looped },
        { TerminalEmission.WrappedAnyCounted, Counting },
        { TerminalEmission.WrappedAny, Kept },
        { TerminalEmission.WrappedFirst, Kept },
        { TerminalEmission.WrappedFirstOrDefault, Kept },
        { TerminalEmission.WrappedLast, Kept },
        { TerminalEmission.WrappedLastOrDefault, Kept },
        { TerminalEmission.WrappedElementAt, Kept },
        { TerminalEmission.WrappedElementAtOrDefault, Kept },
        { TerminalEmission.WrappedContains, Kept },
        { TerminalEmission.WrappedToArray, Looped },
        { TerminalEmission.WrappedToArrayBuffered, Looped },
        { TerminalEmission.SkipTakeCount, Stopped },
        { TerminalEmission.SkipTakeAny, Stopped },
        { TerminalEmission.SkipTakeFirst, Stopped },
        { TerminalEmission.SkipTakeFirstOrDefault, Stopped },
        { TerminalEmission.SkipTakeElementAt, Stopped },
        { TerminalEmission.SkipTakeElementAtOrDefault, Stopped },
        { TerminalEmission.SkipTakeLast, Matched },
        { TerminalEmission.SkipTakeLastOrDefault, Matched },
        { TerminalEmission.IteratorSelectAny, Stopped },
        { TerminalEmission.IteratorSelectFirst, Stopped },
        { TerminalEmission.IteratorSelectFirstOrDefault, Stopped },
        { TerminalEmission.IteratorSelectElementAt, Stopped },
        { TerminalEmission.IteratorSelectElementAtOrDefault, Stopped },
        { TerminalEmission.IteratorSelectLast, Matched },
        { TerminalEmission.IteratorSelectLastOrDefault, Matched },
        { TerminalEmission.GrownToList, Grown },
    };

    public static UnitAnswer Cell(TerminalEmission emission, WalkForm walk) =>
        Supported[emission].Contains(walk)
            ? new UnitAnswer(emission, walk)
            : throw new InvalidOperationException("The emission " + emission + " has no " + walk + " walk.");

    // Answers that each part of the chain gives its own way, so the cell only says how the root is held.
    private static UnitAnswer? Parted(UnitState state, TerminalKind terminal)
    {
        var array = state.Root.Kind == UnitKind.ArrayRoot;
        TerminalEmission? emission = terminal switch
        {
            TerminalKind.Any => TerminalEmission.WrappedAny,
            TerminalKind.First => TerminalEmission.WrappedFirst,
            TerminalKind.FirstOrDefault => TerminalEmission.WrappedFirstOrDefault,
            TerminalKind.Last => TerminalEmission.WrappedLast,
            TerminalKind.LastOrDefault => TerminalEmission.WrappedLastOrDefault,
            TerminalKind.ElementAt => TerminalEmission.WrappedElementAt,
            TerminalKind.ElementAtOrDefault => TerminalEmission.WrappedElementAtOrDefault,
            TerminalKind.Contains => TerminalEmission.WrappedContains,
            _ => null,
        };
        return emission is not { } found ? Enumerated(state, terminal)
            : terminal == TerminalKind.Any && state.CheapCount
                ? Cell(TerminalEmission.WrappedAnyCounted, array ? WalkForm.Array : WalkForm.CountOnly)
            : Cell(found, array ? WalkForm.Array : WalkForm.Enumerator);
    }

    // Count, Sum and ToList of a source with more behind or before it: over an iterator, the walks are the source's.
    public static UnitAnswer? Wrapped(UnitState state, TerminalKind terminal)
    {
        if (!state.HoldsOnlyCollections)
        {
            return Over(state, terminal);
        }

        var array = state.Root.Kind == UnitKind.ArrayRoot;
        var walk = array ? WalkForm.Array : WalkForm.Span;
        return terminal switch
        {
            TerminalKind.Count => Cell(TerminalEmission.WrappedCount, array ? WalkForm.Array : WalkForm.CountOnly),
            TerminalKind.Sum => Cell(TerminalEmission.WrappedSum, walk),
            TerminalKind.ToList => Cell(TerminalEmission.WrappedToList, walk),
            TerminalKind.ToArray => Cell(TerminalEmission.WrappedToArray, walk),
            _ => Parted(state, terminal),
        };
    }

    // No class of a wrapper overrides these: each element arrives by MoveNext, a list by its enumerator.
    private static UnitAnswer? Enumerated(UnitState state, TerminalKind terminal)
    {
        var bare = state.Root.Kind == UnitKind.ArrayRoot ? WalkForm.Array : WalkForm.Enumerator;
        var walk = state.HoldsOnlyCollections ? bare : EnumerationOf(state.Source!, bare);
        return UnitRows.Enumerated.TryGetValue(terminal, out var emission) ? Cell(emission, walk) : null;
    }

    private static WalkForm EnumerationOf(UnitState source, WalkForm bare) =>
        source.HoldsOnlyCollections ? bare : source.Walk(TerminalKind.Sum);

    // Items size the array by the source's cheap count; a Concat only when its first source is a collection.
    private static bool SizesArray(UnitState state) => state.Kind is UnitKind.Concat2 or UnitKind.ConcatN
        ? state.Source!.IsCollection
        : state.CheapCount;

    // A lambda after a wrapper sees every element, and a bare list by its enumerator, for the lambda may change it.
    public static UnitAnswer? Past(UnitState state, TerminalKind terminal)
    {
        TerminalEmission? emission = terminal switch
        {
            TerminalKind.Count => TerminalEmission.WrappedCountOver,
            TerminalKind.Sum => TerminalEmission.WrappedSum,
            TerminalKind.ToList when state.CheapCount => TerminalEmission.WrappedToListFilled,
            TerminalKind.ToList => TerminalEmission.WrappedToListBuffered,
            TerminalKind.ToArray when state.CheapCount => TerminalEmission.WrappedToArray,
            TerminalKind.ToArray => TerminalEmission.WrappedToArrayBuffered,
            _ => null,
        };
        var source = state.Source!;
        var bare = state.Root.Kind == UnitKind.ArrayRoot ? WalkForm.Array : WalkForm.Enumerator;
        var walk = EnumerationOf(source, bare);
        return emission is { } found ? Cell(found, walk) : Parted(state, terminal);
    }

    private static UnitAnswer? Over(UnitState state, TerminalKind terminal)
    {
        TerminalEmission? emission = terminal switch
        {
            TerminalKind.Count => TerminalEmission.WrappedCountOver,
            TerminalKind.Sum => TerminalEmission.WrappedSum,
            TerminalKind.ToList when state.CheapCount => TerminalEmission.WrappedToListCounted,
            TerminalKind.ToList => TerminalEmission.WrappedToListBuffered,
            TerminalKind.ToArray when SizesArray(state) => TerminalEmission.WrappedToArray,
            TerminalKind.ToArray => TerminalEmission.WrappedToArrayBuffered,
            _ => null,
        };
        var asked = terminal == TerminalKind.Count ? TerminalKind.Count : TerminalKind.Sum;
        return emission is { } found ? Cell(found, state.Source!.Walk(asked)) : Parted(state, terminal);
    }
}
