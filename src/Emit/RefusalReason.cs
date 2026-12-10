namespace LinqLite.Emit;

public enum RefusalReason
{
    RootTypeNotSupported,
    LinkOutsideUnitTable,
    NoTerminal,
    QuerySyntax,
    RootElementNotSupported,
    TerminalNotEmitted,
    GenericPlanNotEmitted,
    TypeTextNotSupported,
    ChainShapeNotSupported,
    TypeNotNameable,
    LocationNotInterceptable,
}
