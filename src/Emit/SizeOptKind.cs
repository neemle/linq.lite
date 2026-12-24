namespace LinqLite.Emit;

internal enum SizeOptKind
{
    Root,
    Sequence,
    SizeOptIListWhere,
    SizeOptIListSelect,
    IEnumerableWhere,
    IEnumerableWhereSelect,
    IEnumerableSelect,
    RangeSelect,
    IEnumerableSkipTake,
    IListSkipTake,
    IListSkipTakeSelect,
    CompilerIterator,
}
