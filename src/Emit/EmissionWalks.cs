using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// A flat state over an array is its own root, with no ArrayRoot below it: its walk tells that it reads an array.
internal static class EmissionWalks
{
    private static readonly WalkForm[] Looped =
        [WalkForm.Array, WalkForm.Span, WalkForm.Index, WalkForm.Enumerator, WalkForm.LiveIndex];
    private static readonly WalkForm[] Stopped =
        [WalkForm.Array, WalkForm.Span, WalkForm.Enumerator, WalkForm.LiveIndex];
    private static readonly WalkForm[] Asked = [.. Looped, WalkForm.CountOnly];
    private static readonly WalkForm[] Counting = [WalkForm.Array, WalkForm.CountOnly];
    private static readonly WalkForm[] Sliced = [WalkForm.Array, WalkForm.Span];
    private static readonly WalkForm[] Copied = [WalkForm.Array, WalkForm.Span, WalkForm.Enumerator];
    private static readonly WalkForm[] Backward = [WalkForm.Array, WalkForm.Span];
    private static readonly WalkForm[] Endpoint = [WalkForm.Array, WalkForm.Index];
    private static readonly WalkForm[] Sized = [WalkForm.Array, WalkForm.CountOnly];
    private static readonly WalkForm[] Matched = [WalkForm.Array, WalkForm.Enumerator, WalkForm.LiveIndex];
    private static readonly WalkForm[] Kept = [WalkForm.Array, WalkForm.Enumerator];
    private static readonly WalkForm[] Grown =
        [WalkForm.Array, WalkForm.Enumerator, WalkForm.LiveIndex];
    private static readonly WalkForm[] Held = [WalkForm.CountOnly];
    private static readonly WalkForm[] Passed = [WalkForm.Enumerator];
    private static readonly WalkForm[] Indexed = [WalkForm.Index];

    private static readonly Dictionary<TerminalKind, TerminalEmission> ByPart = new()
    {
        { TerminalKind.Any, TerminalEmission.WrappedAny },
        { TerminalKind.First, TerminalEmission.WrappedFirst },
        { TerminalKind.FirstOrDefault, TerminalEmission.WrappedFirstOrDefault },
        { TerminalKind.Last, TerminalEmission.WrappedLast },
        { TerminalKind.LastOrDefault, TerminalEmission.WrappedLastOrDefault },
        { TerminalKind.ElementAt, TerminalEmission.WrappedElementAt },
        { TerminalKind.ElementAtOrDefault, TerminalEmission.WrappedElementAtOrDefault },
        { TerminalKind.Contains, TerminalEmission.WrappedContains },
    };

    // Every part is enumerated in its order, or as far as the answer, whatever the wrapper is over.
    private static readonly HashSet<TerminalKind> InOrder =
    [
        TerminalKind.Count,
        TerminalKind.Sum,
        TerminalKind.ToList,
        TerminalKind.ToArray,
        TerminalKind.ToHashSet,
        TerminalKind.First,
        TerminalKind.FirstOrDefault,
        TerminalKind.FirstPredicate,
        TerminalKind.FirstOrDefaultPredicate,
        TerminalKind.LastPredicate,
        TerminalKind.LastOrDefaultPredicate,
        TerminalKind.Single,
        TerminalKind.SingleOrDefault,
        TerminalKind.SinglePredicate,
        TerminalKind.SingleOrDefaultPredicate,
        TerminalKind.CountPredicate,
        TerminalKind.AnyPredicate,
        TerminalKind.AllPredicate,
        TerminalKind.Min,
        TerminalKind.Max,
        TerminalKind.Aggregate,
        TerminalKind.AggregateSeed,
        TerminalKind.AggregateSelector,
    ];

    // The same only where the source has no cheap count: System.Linq asks a counted source for it instead.
    private static readonly HashSet<TerminalKind> Uncounted =
    [
        TerminalKind.Any,
        TerminalKind.ElementAt,
        TerminalKind.ElementAtOrDefault,
        TerminalKind.ToDictionary,
        TerminalKind.ToDictionaryElements,
    ];

    private static readonly HashSet<TerminalKind> ByCall =
    [
        TerminalKind.Count,
        TerminalKind.ToList,
        TerminalKind.Any,
        TerminalKind.First,
        TerminalKind.FirstOrDefault,
        TerminalKind.Last,
        TerminalKind.LastOrDefault,
        TerminalKind.ElementAt,
        TerminalKind.ElementAtOrDefault,
        TerminalKind.Contains,
        TerminalKind.ToArray,
    ];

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
        { TerminalEmission.WrappedToList, Copied },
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
        { TerminalEmission.WrappedCall, Kept },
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
        { TerminalEmission.RootCount, Held },
        { TerminalEmission.MappedCount, Passed },
        { TerminalEmission.RepeatToList, Indexed },
        { TerminalEmission.RootSingle, Indexed },
        { TerminalEmission.RootSingleOrDefault, Indexed },
        { TerminalEmission.RootLastMatch, Indexed },
        { TerminalEmission.RootLastOrDefaultMatch, Indexed },
        { TerminalEmission.RangeContains, Held },
        { TerminalEmission.RepeatContains, Indexed },
        { TerminalEmission.RangeToArray, Indexed },
        { TerminalEmission.RangeToList, Indexed },
        { TerminalEmission.RepeatToArray, Indexed },
        { TerminalEmission.RootMin, Indexed },
        { TerminalEmission.RootMax, Indexed },
        { TerminalEmission.ListedElementAt, Endpoint },
        { TerminalEmission.ListedLastMatch, Endpoint },
        { TerminalEmission.ListedLastOrDefaultMatch, Endpoint },
        { TerminalEmission.FusedReduce, Matched },
        { TerminalEmission.FusedToHashSet, Looped },
        { TerminalEmission.FusedToDictionary, Looped },
        { TerminalEmission.FusedSequenceEqual, Looped },
    };

    public static UnitAnswer Cell(TerminalEmission emission, WalkForm walk) =>
        Supported[emission].Contains(walk)
            ? new UnitAnswer(emission, walk)
            : throw new InvalidOperationException("The emission " + emission + " has no " + walk + " walk.");

    public static bool OverArray(UnitState state) => state.Root.Kind == UnitKind.ArrayRoot
        || state.Root.Cell(TerminalKind.Sum)?.Walk == WalkForm.Array;

    private static UnitAnswer? Parted(UnitState state, TerminalKind terminal)
    {
        var array = OverArray(state);
        if (terminal == TerminalKind.Any && state.CheapCount)
        {
            return Cell(TerminalEmission.WrappedAnyCounted, array ? WalkForm.Array : WalkForm.CountOnly);
        }

        return ByPart.TryGetValue(terminal, out var emission)
            ? Cell(emission, array ? WalkForm.Array : WalkForm.Enumerator)
            : Enumerated(state, terminal);
    }

    public static UnitAnswer? Wrapped(UnitState state, TerminalKind terminal) =>
        state.OverACollection ? Called(terminal)
        : state.IsOpen ? Opened(state, terminal)
        : Closed(state, terminal);

    // An opened wrapper is walked part by part, where that walk is what System.Linq does. Over a source it counts
    // cheaply System.Linq answers Any from that count, as at a closed site.
    public static UnitAnswer? Opened(UnitState state, TerminalKind terminal)
    {
        if (InOrder.Contains(terminal) || (!state.CheapCount && Uncounted.Contains(terminal)))
        {
            var spanned = terminal == TerminalKind.Count && Counted(state) == WalkForm.Span;
            return Cell(UnitRows.Sequenced[terminal], spanned ? WalkForm.Span : OpaqueRule.Walk(state));
        }

        return state.CheapCount && terminal == TerminalKind.Any ? Closed(state, terminal) : null;
    }

    // System.Linq counts under an added element or a Concat by the count of the filter itself, over the list's span.
    private static WalkForm Counted(UnitState state) => state.IsWrapper
        ? Counted(state.Source!)
        : state.Walk(TerminalKind.Count);

    private static UnitAnswer? Called(TerminalKind terminal) =>
        ByCall.Contains(terminal) ? Cell(TerminalEmission.WrappedCall, WalkForm.Enumerator)
        : UnitRows.Enumerated.TryGetValue(terminal, out var emission) ? Cell(emission, WalkForm.Enumerator)
        : null;

    private static UnitAnswer? Closed(UnitState state, TerminalKind terminal)
    {
        if (!state.HoldsOnlyCollections)
        {
            return Over(state, terminal);
        }

        var array = OverArray(state);
        var generated = state.Root.Kind is UnitKind.RangeRoot or UnitKind.RepeatRoot;
        var walk = array ? WalkForm.Array : generated ? WalkForm.Enumerator : WalkForm.Span;
        return terminal switch
        {
            TerminalKind.Count => Cell(TerminalEmission.WrappedCount, array ? WalkForm.Array : WalkForm.CountOnly),
            TerminalKind.Sum => Cell(TerminalEmission.WrappedSum, walk),
            TerminalKind.ToList => Cell(Listed(state), walk),
            TerminalKind.ToArray => Cell(TerminalEmission.WrappedToArray, walk),
            _ => Parted(state, terminal),
        };
    }

    private static TerminalEmission Listed(UnitState state) =>
        state.CheapCount ? TerminalEmission.WrappedToList : TerminalEmission.WrappedToListBuffered;

    private static UnitAnswer? Enumerated(UnitState state, TerminalKind terminal)
    {
        var bare = OverArray(state) ? WalkForm.Array : WalkForm.Enumerator;
        var walk = state.HoldsOnlyCollections ? bare : EnumerationOf(state.Source!, bare);
        return UnitRows.Enumerated.TryGetValue(terminal, out var emission) ? Cell(emission, walk) : null;
    }

    private static WalkForm EnumerationOf(UnitState source, WalkForm bare) =>
        source.HoldsOnlyCollections ? bare : source.Walk(TerminalKind.Sum);

    private static bool SizesArray(UnitState state) => state.Kind is UnitKind.Concat2 or UnitKind.ConcatN
        ? state.Source!.IsCollection
        : state.CheapCount;

    public static UnitAnswer? Past(UnitState state, TerminalKind terminal)
    {
        var bare = OverArray(state) ? WalkForm.Array : WalkForm.Enumerator;
        var walk = EnumerationOf(state.Source!, bare);
        var counted = state.CheapCount;
        return Collected(terminal, counted, counted, TerminalEmission.WrappedToListFilled) is { } found
            ? Cell(found, walk)
            : Parted(state, terminal);
    }

    private static UnitAnswer? Over(UnitState state, TerminalKind terminal)
    {
        var asked = terminal == TerminalKind.Count ? TerminalKind.Count : TerminalKind.Sum;
        var sized = SizesArray(state);
        return Collected(terminal, state.CheapCount, sized, TerminalEmission.WrappedToListCounted) is { } found
            ? Cell(found, state.Source!.Walk(asked))
            : Parted(state, terminal);
    }

    private static TerminalEmission? Collected(
        TerminalKind terminal,
        bool counted,
        bool sized,
        TerminalEmission list) =>
        terminal switch
        {
            TerminalKind.Count => TerminalEmission.WrappedCountOver,
            TerminalKind.Sum => TerminalEmission.WrappedSum,
            TerminalKind.ToList => counted ? list : TerminalEmission.WrappedToListBuffered,
            TerminalKind.ToArray => sized ? TerminalEmission.WrappedToArray : TerminalEmission.WrappedToArrayBuffered,
            _ => null,
        };
}
