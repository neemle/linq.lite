using LinqLite.Emit;

namespace LinqLite.Oracle;

internal sealed record WrapperLink(OperatorKind Op, RootKind? Operand = null);
