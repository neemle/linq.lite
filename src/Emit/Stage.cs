namespace LinqLite.Emit;

public sealed record Stage(OperatorKind Operator, string ArgumentType, string ResultElementType, Location Location);
