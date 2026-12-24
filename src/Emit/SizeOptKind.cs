namespace LinqLite.Emit;

internal enum SizeOptKind
{
    Root,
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
