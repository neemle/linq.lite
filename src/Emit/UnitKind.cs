namespace LinqLite.Emit;

public enum UnitKind
{
    ArrayRoot,
    ArrayWhere,
    ArraySelect,
    ArrayWhereSelect,
    ArrayIEnumerableWhere,
    ArrayIEnumerableWhereSelect,
    ListRoot,
    ListWhere,
    ListSelect,
    ListWhereSelect,
    ListIEnumerableWhere,
    ListIEnumerableWhereSelect,
    IListSkipTake,
    IListSkipTakeSelect,
    IEnumerableWhere,
    IEnumerableWhereSelect,
    AppendPrepend1,
    IEnumerableSkipTake,
    IteratorSelect,
    ArrayOpaqueSequence,
    ListOpaqueSequence,
    Concat2,
    ArrayIEnumerableSelect,
    ListIEnumerableSelect,
}
