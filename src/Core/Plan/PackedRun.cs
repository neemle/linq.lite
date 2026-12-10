namespace Neemle.LinqLite.Core.Plan;

public static class PackedRun
{
    public const int ParameterLimit = 5;

    public static bool Applies(QueryPlan plan) =>
        !plan.Staged && plan.Operators.Length > 0 && plan.Operators.All(o => o is ConcatOp)
        && Parameters(plan) > ParameterLimit;

    private static int Parameters(QueryPlan plan) =>
        1 + plan.Operators.Length + (plan.Terminal is ElementAtT or ContainsT ? 1 : 0);

    public static string ArrayType(string element) => $"global::System.Collections.Generic.IList<{element}>[]";
}
