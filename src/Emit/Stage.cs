namespace LinqLite.Emit;

public sealed record Stage(
    OperatorKind Operator,
    ArgumentKind ArgumentKind,
    string ArgumentType,
    string ResultElementType,
    Location Location,
    RootKind? OperandRoot = null,
    OperandShape OperandShape = OperandShape.Open);
