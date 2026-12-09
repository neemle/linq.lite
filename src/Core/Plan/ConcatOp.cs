namespace Neemle.LinqLite.Core.Plan;

public sealed record ConcatOp(ValueSlot Second, Source Class) : Operator;
