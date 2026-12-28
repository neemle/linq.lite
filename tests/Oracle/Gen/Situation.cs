namespace LinqLite.Oracle;

internal enum Situation
{
    Empty,
    One,
    Many,
    PredicateThrows,
    SelectorThrows,
    Overflow,
    OverflowTail,
    NullSource,
    NullPredicate,
    NullSelector,
    NullTerminal,
    TerminalThrows,
    TerminalDecides,
    NoMatch,
    NullResult,
    RootThrows,
}
