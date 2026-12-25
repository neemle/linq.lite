using LinqLite.Emit;
using LinqLite.Emit.Core;

namespace LinqLite.Integration.Tests;

// The chains of the core's roles, their data situations, and the comparison of a plan's run with System.Linq's.
internal static class PlanDifferential
{
    public const string Letters = "WS";

    private const int ExhaustiveSize = 3;

    // The plan the adapter of the core gives for the chain over an int array; null where it leaves the chain.
    public static CorePlan? Plan(string links, TerminalKind sink) =>
        CorePlanner.Of(EmitterPlans.Build(links, sink) with { Core = true });

    public static IEnumerable<string> Chains(int longest)
    {
        List<string> grown = [string.Empty];
        for (var length = 0; length <= longest; length++)
        {
            foreach (var links in grown)
            {
                yield return links;
            }

            grown = [.. grown.SelectMany(links => Letters.Select(letter => links + letter))];
        }
    }

    public static string? FirstDifference(
        CorePlan plan,
        string links,
        IEnumerable<PlanSituation> situations,
        PlanLaws laws)
    {
        var sink = plan.Sink.Kind;
        foreach (var situation in situations)
        {
            var real = new PlanWorld(links, situation);
            var wanted = PlanAnswer.Of(real, () => PlanReference.Run(links, sink, real));
            var own = new PlanWorld(links, situation);
            var got = PlanAnswer.Of(own, () => new PlanInterpreter(laws).Run(plan, own));
            if (wanted != got)
            {
                return $"{links} into {sink}, {situation}\n  System.Linq: {wanted}\n  the plan:    {got}";
            }
        }

        return null;
    }

    // Arrays up to three: each null argument; every filter answer, every call throwing, the array left or written.
    public static IEnumerable<PlanSituation> Exhaustive(string links, TerminalKind sink)
    {
        var filters = links.Count(letter => letter == 'W');
        for (var size = 0; size <= ExhaustiveSize; size++)
        {
            foreach (var absent in Enumerable.Range(PlanWorld.NoSource, links.Length + 1))
            {
                yield return new PlanSituation(size, ulong.MaxValue, absent);
            }

            for (var verdicts = 0UL; verdicts < 1UL << (size * filters); verdicts++)
            {
                var calm = new PlanSituation(size, verdicts);
                foreach (var situation in Throwing(links, sink, calm)
                    .Concat(Throwing(links, sink, calm with { Disturbs = true })))
                {
                    yield return situation;
                }
            }
        }
    }

    public static PlanSituation Draw(Random random, int length)
    {
        var size = random.Next(13);
        var verdicts = random.Next(4) == 0 ? ulong.MaxValue : (ulong)(random.NextInt64() | random.NextInt64());
        int? absent = random.Next(8) == 0 ? random.Next(PlanWorld.NoSource, length) : null;
        var throwAt = random.Next(3) == 0 ? random.Next((size * length) + 1) : -1;
        return new PlanSituation(size, verdicts, absent, throwAt, random.Next(4) == 0);
    }

    // The run as it is, then one for each lambda call System.Linq makes in it, throwing there.
    private static IEnumerable<PlanSituation> Throwing(string links, TerminalKind sink, PlanSituation calm)
    {
        var world = new PlanWorld(links, calm);
        PlanAnswer.Of(world, () => PlanReference.Run(links, sink, world));
        yield return calm;
        for (var at = 0; at < world.Calls; at++)
        {
            yield return calm with { ThrowAt = at };
        }
    }
}
