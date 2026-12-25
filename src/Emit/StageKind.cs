namespace LinqLite.Emit;

internal enum StageKind
{
    Inline,
    Barrier,
    FanOut,
    SecondCursor,
    MultiSource,
}
