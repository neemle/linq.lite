namespace LinqLite.Emit;

// Consumed is the element text the link reads, where it is spelled otherwise than what the link before it made.
public sealed record Stage(
    OperatorKind Operator,
    ArgumentKind ArgumentKind,
    string ArgumentType,
    string ResultElementType,
    Location Location,
    RootKind? OperandRoot = null,
    string? Consumed = null);
