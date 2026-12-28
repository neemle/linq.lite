namespace LinqLite.Emit;

// How one quiet key sorts without a comparison delegate; None leaves it to the sort System.Linq runs.
public enum SortKey
{
    None,
    Signed,
    Unsigned,
    Span,
    Time,
    Offset,
    Real,
    Money,
}
