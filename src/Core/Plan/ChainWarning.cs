namespace Neemle.LinqLite.Core.Plan;

public static class ChainWarning
{
    public const int PlainFrom = 200;

    public const int StagedFrom = 48;

    public const string Text =
        "this chain has so many operands that the code generated for it is large (it grows with the square of the "
        + "operands that run code), and a member that holds a chain of several hundred calls may not compile in the "
        + "host's trial, which leaves every site of the member to the old planner; split the query";

    public static bool Applies(QueryPlan plan) =>
        plan.Staged ? Operands(plan) >= StagedFrom : plan.Operators.Count(o => o is ConcatOp) >= PlainFrom;

    public static int Operands(QueryPlan plan) =>
        plan.Operators.Count(o => o is ConcatOp or AppendOp or PrependOp or DefaultIfEmptyOp { Default: not null });
}
