namespace LinqLite.Emit;

internal enum SizeOptKind
{
    Root,
    SizeOptIListWhere,
    SizeOptIListSelect,
    IEnumerableWhere,
    IEnumerableWhereSelect,
    IEnumerableSelect,
    IEnumerableSkipTake,
    IListSkipTake,
    IListSkipTakeSelect,
    CompilerIterator,
}
