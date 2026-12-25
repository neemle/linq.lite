namespace LinqLite.Emit;

public enum RefusalReason
{
    RootTypeNotSupported,
    LinkOutsideUnitTable,
    NoTerminal,
    QuerySyntax,
    RootElementNotSupported,
    TerminalNotEmitted,
    TypeTextNotSupported,
    ChainShapeNotSupported,
    TypeNotNameable,
    LocationNotInterceptable,
    ChainTooLong,
    ReservedNameTaken,
    LanguageVersionNotSupported,
    GeneratedCodeNotSound,
}
