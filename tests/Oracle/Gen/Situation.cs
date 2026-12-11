namespace LinqLite.Oracle;

internal enum Situation
{
    Empty,
    One,
    Many,
    PredicateThrows,
    SelectorThrows,
    Overflow,
    NullSource,
    NullPredicate,
    NullSelector,
}
