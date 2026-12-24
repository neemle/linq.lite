using System.Collections.Generic;

namespace LinqLite.Emit;

// What the states of a generated root answer: the bare root, an IList in the reference, and a select over it.
internal static class RootAnswers
{
    private static readonly Dictionary<TerminalKind, UnitAnswer> OfBare = new()
    {
        { TerminalKind.Count, Cell(TerminalEmission.RootCount, WalkForm.CountOnly) },
        { TerminalKind.Sum, Looped(TerminalEmission.FusedSum) },
    };

    private static readonly Dictionary<TerminalKind, UnitAnswer> OfMapped = new()
    {
        { TerminalKind.Count, Looped(TerminalEmission.MappedCount) },
        { TerminalKind.Sum, Looped(TerminalEmission.FusedSum) },
        { TerminalKind.ToList, Cell(TerminalEmission.FusedToList, WalkForm.Index) },
    };

    public static UnitAnswer? Bare(TerminalKind terminal) =>
        OfBare.TryGetValue(terminal, out var cell) ? cell : null;

    public static UnitAnswer? Mapped(TerminalKind terminal) =>
        OfMapped.TryGetValue(terminal, out var cell) ? cell : null;

    public static UnitAnswer Cell(TerminalEmission emission, WalkForm walk) => EmissionWalks.Cell(emission, walk);

    private static UnitAnswer Looped(TerminalEmission emission) => Cell(emission, WalkForm.Enumerator);
}
