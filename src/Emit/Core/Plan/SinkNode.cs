namespace LinqLite.Emit.Core;

// The terminal call of a plan.
internal sealed record SinkNode(
    TerminalKind Kind,
    string ResultType,
    Location Location,
    EquatableArray<TerminalArgument> Arguments = default);
