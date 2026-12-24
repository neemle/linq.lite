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
    IEnumerableSkipTake,
    IListSkipTake,
    IListSkipTakeSelect,
    CompilerIterator,
}
