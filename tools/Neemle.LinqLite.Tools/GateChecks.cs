using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class GateChecks
{
    public static IReadOnlyList<string> Problems(IReadOnlyList<string> expected, IReadOnlyList<LegManifest> legs)
    {
        if (legs.Count == 0)
        {
            return ["no leg manifest was found"];
        }

        return
        [
            .. Legs(legs),
            .. Partition(expected, legs),
            .. Coverage(expected, legs),
            .. Rows(legs),
            .. Listed(expected),
        ];
    }

    public static IReadOnlyList<ScenarioMeasure> Merge(IReadOnlyList<string> expected, IReadOnlyList<LegManifest> legs)
    {
        var byName = legs.SelectMany(l => l.Scenarios).ToDictionary(s => s.Name);
        return expected.Select(n => byName[n]).ToList();
    }

    private static IEnumerable<string> Listed(IReadOnlyList<string> expected)
    {
        foreach (var name in JitInformational.All.Except(expected))
        {
            yield return $"the JIT informational list names scenario {name}, which is not in expected.txt";
        }

        foreach (var name in InstrWarnings.Names.Except(expected))
        {
            yield return $"the instruction warning list names scenario {name}, which is not in expected.txt";
        }
    }

    private static int? OneCount(IReadOnlyList<LegManifest> legs)
    {
        return ShardIndexes.OneCount(legs.Select(l => l.Shard).ToList());
    }

    private static IEnumerable<string> Legs(IReadOnlyList<LegManifest> legs)
    {
        foreach (var problem in ShardIndexes.Problems(legs.Select(l => l.Shard).ToList(), "leg"))
        {
            yield return problem;
        }

        if (legs.Select(l => l.Calls).Distinct().Count() != 1)
        {
            yield return "the legs used different call counts";
        }
    }

    private static IEnumerable<string> Partition(IReadOnlyList<string> expected, IReadOnlyList<LegManifest> legs)
    {
        if (OneCount(legs) is not { } count)
        {
            yield break;
        }

        foreach (var leg in legs)
        {
            var assigned = LegSplit.Names(expected, new ShardSpec(leg.Index, count));
            if (leg.Names.Count == 0)
            {
                yield return $"leg {leg.Index} selected no scenario";
            }
            else if (!leg.Names.SequenceEqual(assigned))
            {
                yield return $"leg {leg.Index} selected names that differ from the names the rule assigns to it";
            }
        }
    }

    private static IEnumerable<string> Coverage(IReadOnlyList<string> expected, IReadOnlyList<LegManifest> legs)
    {
        var measured = legs.SelectMany(l => l.Scenarios.Select(s => s.Name)).ToList();
        foreach (var name in measured.GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key))
        {
            yield return $"scenario {name} was measured more than once";
        }

        foreach (var name in expected.Except(measured))
        {
            yield return $"scenario {name} of expected.txt was not measured";
        }

        foreach (var name in measured.Except(expected))
        {
            yield return $"scenario {name} was measured but is not in expected.txt";
        }

        foreach (var leg in legs.Where(l => !l.Scenarios.Select(s => s.Name).SequenceEqual(l.Names)))
        {
            yield return $"leg {leg.Index} measured other scenarios than it selected";
        }
    }

    private static IEnumerable<string> Rows(IReadOnlyList<LegManifest> legs)
    {
        foreach (var scenario in legs.SelectMany(l => l.Scenarios))
        {
            if (!scenario.Runs.Select(r => r.Binary).SequenceEqual(InstrBinaries.Labels))
            {
                yield return $"scenario {scenario.Name} does not hold the four runs in the order of the binaries";
            }

            if (scenario.Mark.Length == 0)
            {
                yield return $"scenario {scenario.Name} has no gate mark";
            }
        }
    }
}
