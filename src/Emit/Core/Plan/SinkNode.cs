namespace LinqLite.Emit.Core;

internal sealed record SinkNode(
    TerminalKind Kind,
    string ResultType,
    Location Location,
    EquatableArray<TerminalArgument> Arguments = default);
