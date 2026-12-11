namespace LinqLite.Oracle;

internal sealed record FamilySelection(
    ChainFamily Family,
    int Total,
    int? Cap,
    IReadOnlyList<Shape> Shapes,
    int Strata = 0)
{
    public string Mode => Shapes.Count < Total ? "sample" : "all";

    public string Line =>
        "mode: " + Family + " " + Mode + " " + Shapes.Count + " of " + Total
        + (Cap is { } cap ? " (cap " + cap + ", seed " + Sampling.Seed + ", " + Strata + " strata)" : " (fixed set)");

    public static bool RunsOverflow(ChainFamily family) => family is not (ChainFamily.Typed or ChainFamily.Cycle);

    public bool Applies(CorpusEntry entry) =>
        RunsOverflow(Family) || entry.Situation is not (Situation.Overflow or Situation.OverflowTail);
}
