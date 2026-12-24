using System.Collections.Generic;

namespace LinqLite.Emit;

// What the states of a generated root answer: the bare root, an IList in the reference, and a select over it.
internal static class RootAnswers
{
    private static readonly Dictionary<TerminalKind, UnitAnswer> Shared = new()
    {
        { TerminalKind.Sum, Looped(TerminalEmission.FusedSum) },
        { TerminalKind.CountPredicate, Looped(TerminalEmission.FusedCountPredicate) },
        { TerminalKind.AnyPredicate, Looped(TerminalEmission.FusedAnyPredicate) },
        { TerminalKind.AllPredicate, Looped(TerminalEmission.FusedAllPredicate) },
        { TerminalKind.Any, Cell(TerminalEmission.AnyCheapLength, WalkForm.CountOnly) },
        { TerminalKind.First, Cell(TerminalEmission.FirstFound, WalkForm.Index) },
        { TerminalKind.FirstOrDefault, Cell(TerminalEmission.FirstOrDefaultFound, WalkForm.Index) },
        { TerminalKind.Last, Cell(TerminalEmission.LastAtEnd, WalkForm.Index) },
        { TerminalKind.LastOrDefault, Cell(TerminalEmission.LastOrDefaultAtEnd, WalkForm.Index) },
        { TerminalKind.FirstPredicate, Looped(TerminalEmission.FirstMatch) },
        { TerminalKind.FirstOrDefaultPredicate, Looped(TerminalEmission.FirstOrDefaultMatch) },
        { TerminalKind.SinglePredicate, Looped(TerminalEmission.SingleMatch) },
        { TerminalKind.SingleOrDefaultPredicate, Looped(TerminalEmission.SingleOrDefaultMatch) },
        { TerminalKind.ElementAt, Cell(TerminalEmission.ElementAtIndexed, WalkForm.Index) },
        { TerminalKind.ElementAtOrDefault, Cell(TerminalEmission.ElementAtOrDefaultIndexed, WalkForm.Index) },
        { TerminalKind.Aggregate, Looped(TerminalEmission.FusedAggregate) },
        { TerminalKind.AggregateSeed, Looped(TerminalEmission.FusedAggregateSeed) },
        { TerminalKind.AggregateSelector, Looped(TerminalEmission.FusedAggregateSelector) },
        { TerminalKind.ToHashSet, Looped(TerminalEmission.FusedToHashSet) },
        { TerminalKind.ToDictionary, Looped(TerminalEmission.FusedToDictionary) },
        { TerminalKind.ToDictionaryElements, Looped(TerminalEmission.FusedToDictionary) },
        { TerminalKind.SequenceEqual, Looped(TerminalEmission.FusedSequenceEqual) },
    };

    private static readonly Dictionary<TerminalKind, UnitAnswer> OfBare = new(Shared)
    {
        [TerminalKind.Count] = Cell(TerminalEmission.RootCount, WalkForm.CountOnly),
        [TerminalKind.LastPredicate] = Cell(TerminalEmission.RootLastMatch, WalkForm.Index),
        [TerminalKind.LastOrDefaultPredicate] = Cell(TerminalEmission.RootLastOrDefaultMatch, WalkForm.Index),
        [TerminalKind.Single] = Cell(TerminalEmission.RootSingle, WalkForm.Index),
        [TerminalKind.SingleOrDefault] = Cell(TerminalEmission.RootSingleOrDefault, WalkForm.Index),
        [TerminalKind.Min] = Cell(TerminalEmission.RootMin, WalkForm.Index),
        [TerminalKind.Max] = Cell(TerminalEmission.RootMax, WalkForm.Index),
    };

    private static readonly Dictionary<TerminalKind, UnitAnswer> OfMapped = new(Shared)
    {
        [TerminalKind.Count] = Looped(TerminalEmission.MappedCount),
        [TerminalKind.LastPredicate] = Looped(TerminalEmission.LastMatch),
        [TerminalKind.LastOrDefaultPredicate] = Looped(TerminalEmission.LastOrDefaultMatch),
        [TerminalKind.Single] = Looped(TerminalEmission.SingleElement),
        [TerminalKind.SingleOrDefault] = Looped(TerminalEmission.SingleOrDefaultElement),
        [TerminalKind.Contains] = Looped(TerminalEmission.ContainsValue),
        [TerminalKind.ToList] = Cell(TerminalEmission.FusedToList, WalkForm.Index),
        [TerminalKind.ToArray] = Cell(TerminalEmission.FusedToArray, WalkForm.Index),
        [TerminalKind.Min] = Looped(TerminalEmission.FusedMin),
        [TerminalKind.Max] = Looped(TerminalEmission.FusedMax),
    };

    public static UnitAnswer? Bare(TerminalKind terminal) =>
        OfBare.TryGetValue(terminal, out var cell) ? cell : null;

    public static UnitAnswer? Mapped(TerminalKind terminal) =>
        OfMapped.TryGetValue(terminal, out var cell) ? cell : null;

    public static UnitAnswer Cell(TerminalEmission emission, WalkForm walk) => EmissionWalks.Cell(emission, walk);

    private static UnitAnswer Looped(TerminalEmission emission) => Cell(emission, WalkForm.Enumerator);
}
