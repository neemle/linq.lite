namespace LinqLite.Emit;

public sealed record Terminal(
    TerminalKind Kind,
    string ResultType,
    Location Location,
    EquatableArray<TerminalArgument> Arguments = default,
    string? SourceElement = null);
