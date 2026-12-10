namespace Neemle.LinqLite.Core.Plan;

public static class ConcatLimit
{
    public const int Most = 201;

    public const int MostStaged = 48;

    public const string Reason =
        "a run of this many Concat calls is out of scope: the generated form of a run of this length is not composed";

    public const string StagedReason =
        "a chain with this many operands, some of which run code, is out of scope: its stages repeat the state of the "
        + "stages before them, so the generated form grows with the square of their number";

    public static int StagedOperands(QueryPlan plan) =>
        plan.Operators.Count(o => o is ConcatOp or AppendOp or PrependOp or DefaultIfEmptyOp { Default: not null });
}
