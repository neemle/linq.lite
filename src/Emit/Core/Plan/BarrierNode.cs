namespace LinqLite.Emit.Core;

internal sealed record BarrierNode(int Link, OperatorKind Operator, string Input, string Output, Location Location);
