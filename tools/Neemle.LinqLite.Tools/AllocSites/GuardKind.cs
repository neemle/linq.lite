namespace Neemle.LinqLite.Tools;

internal enum GuardKind
{
    Unrecognised,
    Unconditional,
    NullTest,
    TypeTest,
    ValueTest,
    ExceptionHandler,
}
