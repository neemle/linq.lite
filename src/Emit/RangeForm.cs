namespace LinqLite.Emit;

// How one effective plan reads a Take(Range): from the start, from a cheap count, or from the end without a count.
internal enum RangeForm
{
    FromStart,
    Counted,
    KeepsLast,
    HoldsBack,
}
