namespace LinqLite.Emit;

// Consumed is the element text the link reads, where it differs from what is made; Viewed, where the type is wider.
public sealed record Stage(
    OperatorKind Operator,
    ArgumentKind ArgumentKind,
    string ArgumentType,
    string ResultElementType,
    Location Location,
    RootKind? OperandRoot = null,
    string? Consumed = null,
    bool Viewed = false,
    Location? OperandLocation = null,
    OperandShape OperandShape = OperandShape.Open);
