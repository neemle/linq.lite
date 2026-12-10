using Neemle.LinqLite.Core.Plan;

internal static class ChainWarningTests
{
    internal static void PlainRun()
    {
        foreach (var calls in new[] { ChainWarning.PlainFrom - 1, ChainWarning.PlainFrom })
            Harness.Require(ChainWarning.Applies(Concats(calls, staged: false)) == (calls == ChainWarning.PlainFrom),
                $"a plain run of {calls} calls");
    }

    internal static void StagedChainOfEveryOperator()
    {
        var element = new ElementType("int");
        Func<PlanBuilder, PlanBuilder>[] calls =
        [
            b => b.Append(), b => b.Prepend(), b => b.DefaultIfEmpty(true), b => b.Concat(new ArraySource(element)),
        ];
        foreach (var call in calls)
            foreach (var count in new[] { ChainWarning.StagedFrom - 1, ChainWarning.StagedFrom })
            {
                var builder = PlanBuilder.From(new ArraySource(element));
                for (var i = 0; i < count; i++) _ = call(builder);
                var warns = ChainWarning.Applies(builder.ToArray() with { Staged = true });
                Harness.Require(warns == (count == ChainWarning.StagedFrom), $"{count} operands, warned: {warns}");
            }
    }

    private static QueryPlan Concats(int calls, bool staged)
    {
        var array = new ArraySource(new ElementType("int"));
        var builder = PlanBuilder.From(array);
        for (var i = 0; i < calls; i++) builder.Concat(array, plain: !staged);
        return builder.Count() with { Staged = staged };
    }
}
