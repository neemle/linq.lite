namespace LinqLite.Emit;

// How a generated method reaches its call: the compiler intercepts an invocation, a clause is patched afterwards.
public enum SiteKind
{
    Call,
    QueryClause,
}
