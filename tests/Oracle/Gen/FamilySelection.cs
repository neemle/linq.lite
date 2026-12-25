namespace LinqLite.Oracle;

internal sealed record FamilySelection(ChainFamily Family, int Total, IReadOnlyList<Shape> Shapes, bool Derived)
{
    public string Line => "mode: " + Family + (Covers ? " covering " : " all ") + Shapes.Count + " of " + Total
        + (Covers ? " (every sequence of links)" : Derived ? " (exhaustive)" : " (fixed set)");

    private bool Covers => Derived && Shapes.Count < Total;

    public static bool RunsOverflow(ChainFamily family) =>
        family is not (ChainFamily.Typed or ChainFamily.Cycle or ChainFamily.Later);

    public bool Applies(CorpusEntry entry) =>
        RunsOverflow(Family) || entry.Situation is not (Situation.Overflow or Situation.OverflowTail);
}
