using Neemle.LinqLite.Core.Plan;
using Neemle.LinqLite.Core.Rules;

internal static class ConcatLimitTests
{
    internal static void Boundary()
    {
        var below = Refusal(ConcatLimit.Most - 1);
        Harness.Require(below == null, "a run below the limit was refused: " + below);
        foreach (var calls in new[] { ConcatLimit.Most, ConcatLimit.Most + 1 })
            Harness.Require(Refusal(calls) == ConcatLimit.Reason, $"a run of {calls} Concat calls was not refused");
    }

    internal static void StagedBoundary()
    {
        var below = Refusal(ConcatLimit.MostStaged - 1, staged: true);
        Harness.Require(below == null, "a staged run below the limit was refused: " + below);
        foreach (var calls in new[] { ConcatLimit.MostStaged, ConcatLimit.MostStaged + 1 })
            Harness.Require(Refusal(calls, staged: true) == ConcatLimit.StagedReason,
                $"a staged run of {calls} Concat calls was not refused");
    }

    internal static void StagedBoundaryOfEveryOperator()
    {
        var element = new ElementType("int");
        Func<PlanBuilder, PlanBuilder>[] calls =
        [
            b => b.Append(), b => b.Prepend(), b => b.DefaultIfEmpty(true), b => b.Concat(new ArraySource(element)),
        ];
        foreach (var call in calls)
            foreach (var count in new[] { ConcatLimit.MostStaged - 1, ConcatLimit.MostStaged })
            {
                var builder = PlanBuilder.From(new ArraySource(element));
                for (var i = 0; i < count; i++) _ = call(builder);
                var refused = ThrowsBound(builder.ToArray() with { Staged = true });
                Harness.Require(refused == (count == ConcatLimit.MostStaged), $"{count} calls, refused: {refused}");
            }
    }

    private static bool ThrowsBound(QueryPlan plan)
    {
        try
        {
            Registry.CheckShape(plan);
            return false;
        }
        catch (RuleStop stop)
        {
            return stop.Message == ConcatLimit.StagedReason;
        }
    }

    private static string? Refusal(int calls, bool staged = false)
    {
        var array = new ArraySource(new ElementType("int"));
        var builder = PlanBuilder.From(array);
        for (var i = 0; i < calls; i++) builder.Concat(array, plain: !staged);
        try
        {
            Registry.CheckShape(builder.Count() with { Staged = staged });
            return null;
        }
        catch (RuleStop stop)
        {
            return stop.Message;
        }
    }
}
