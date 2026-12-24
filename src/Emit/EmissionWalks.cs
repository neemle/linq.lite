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
    private static readonly WalkForm[] Counting = [WalkForm.Array, WalkForm.CountOnly];
    private static readonly WalkForm[] Sliced = [WalkForm.Array, WalkForm.Span];
    private static readonly WalkForm[] Backward = [WalkForm.Array, WalkForm.Span];
    private static readonly WalkForm[] Endpoint = [WalkForm.Array, WalkForm.Index];
    private static readonly WalkForm[] Sized = [WalkForm.Array, WalkForm.CountOnly];
    private static readonly WalkForm[] Matched = [WalkForm.Array, WalkForm.Enumerator, WalkForm.LiveIndex];
    private static readonly WalkForm[] Grown = [WalkForm.Array, WalkForm.Enumerator];
    private static readonly WalkForm[] Held = [WalkForm.CountOnly];
    private static readonly WalkForm[] Passed = [WalkForm.Enumerator];
    private static readonly WalkForm[] Indexed = [WalkForm.Index];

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
        { TerminalEmission.WrappedSum, Sliced },
        { TerminalEmission.WrappedToList, Sliced },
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
    };

    public static UnitAnswer Cell(TerminalEmission emission, WalkForm walk) =>
        Supported[emission].Contains(walk)
            ? new UnitAnswer(emission, walk)
            : throw new InvalidOperationException("The emission " + emission + " has no " + walk + " walk.");

    // Count, Sum and ToList over a bare root with more behind or before it.
    public static UnitAnswer? Wrapped(UnitState state, TerminalKind terminal)
    {
        var array = state.Source!.Kind == UnitKind.ArrayRoot;
        var walk = array ? WalkForm.Array : WalkForm.Span;
        return terminal switch
        {
            TerminalKind.Count => Cell(TerminalEmission.WrappedCount, array ? WalkForm.Array : WalkForm.CountOnly),
            TerminalKind.Sum => Cell(TerminalEmission.WrappedSum, walk),
            TerminalKind.ToList => Cell(TerminalEmission.WrappedToList, walk),
            _ => null,
        };
    }
}
