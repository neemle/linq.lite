namespace LinqLite.Integration.Tests;

internal sealed record ThrowPair(string Name, ThrowReading Generated, ThrowReading Linq)
{
    public bool Holds =>
        Generated.Outcome == Linq.Outcome
        && Generated.Outcome != "answered"
        && Generated.Bytes <= Linq.Bytes
        && Generated.Frames <= Linq.Frames;

    public override string ToString() => Name + ": " + Generated.Bytes + "/" + Linq.Bytes + " " + Generated.Frames
        + "/" + Linq.Frames + " " + Generated.Outcome + " / " + Linq.Outcome;
}
