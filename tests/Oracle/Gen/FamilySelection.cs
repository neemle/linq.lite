namespace LinqLite.Oracle;

internal sealed record FamilySelection(ChainFamily Family, int Total, IReadOnlyList<Shape> Shapes, bool Derived)
{
    public string Line =>
        "mode: " + Family + " all " + Shapes.Count + " of " + Total + (Derived ? " (exhaustive)" : " (fixed set)");

    public static bool RunsOverflow(ChainFamily family) => family is not (ChainFamily.Typed or ChainFamily.Cycle);

    public bool Applies(CorpusEntry entry) =>
        RunsOverflow(Family) || entry.Situation is not (Situation.Overflow or Situation.OverflowTail);
}
