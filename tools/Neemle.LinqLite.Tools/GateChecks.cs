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

        return [.. Legs(legs), .. Partition(expected, legs), .. Coverage(expected, legs), .. Rows(legs)];
    }

    public static IReadOnlyList<ScenarioMeasure> Merge(IReadOnlyList<string> expected, IReadOnlyList<LegManifest> legs)
    {
        var byName = legs.SelectMany(l => l.Scenarios).ToDictionary(s => s.Name);
        return expected.Select(n => byName[n]).ToList();
    }

    private static int? OneCount(IReadOnlyList<LegManifest> legs)
    {
        var counts = legs.Select(l => l.Count).Distinct().ToList();
        return counts.Count == 1 && counts[0] >= 1 ? counts[0] : null;
    }

    private static IEnumerable<string> Legs(IReadOnlyList<LegManifest> legs)
    {
        if (OneCount(legs) is { } count)
        {
            foreach (var problem in Indexes(legs.Select(l => l.Index).ToList(), count))
            {
                yield return problem;
            }
        }
        else
        {
            yield return "the legs do not agree on one leg count of at least 1";
        }

        if (legs.Select(l => l.Calls).Distinct().Count() != 1)
        {
            yield return "the legs used different call counts";
        }
    }

    private static IEnumerable<string> Indexes(IReadOnlyList<int> seen, int count)
    {
        foreach (var index in Enumerable.Range(0, count).Except(seen))
        {
            yield return $"leg {index} of {count} is missing";
        }

        foreach (var index in seen.GroupBy(i => i).Where(g => g.Count() > 1).Select(g => g.Key))
        {
            yield return $"leg {index} appears more than once";
        }

        foreach (var index in seen.Where(i => i < 0 || i >= count).Distinct())
        {
            yield return $"leg index {index} is outside 0 to {count - 1}";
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
            var assigned = expected.Where(new ShardSpec(leg.Index, count).Owns).ToList();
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
