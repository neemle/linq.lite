using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal sealed class DemoReport(string root, TextWriter error)
{
    private bool failed;

    public int Run(string on, string off, TextWriter output)
    {
        if (File.ReadLines(off).Any(line => line.Contains("\"ruleId\": \"LQL0001\"", StringComparison.Ordinal)))
        {
            error.WriteLine("demo report: the generator-off build reports intercepted chains");
            return 1;
        }

        var operators = UnitOperators.Read(File.ReadAllText(Path.Join(root, "src", "Emit", "UnitRows.cs")));
        var sources = new DemoSources(Path.Join(root, "samples", "Demo"));
        // A warning the generated sources suppress is in the report too, and is not a chain.
        var seen = SarifLines.Sites(on).Where(site => site.StartsWith("LQL", StringComparison.Ordinal)).ToList();
        var (total, expect) = Listed(sources, operators, seen);
        var made = Totals(on, seen.Count, total, expect);
        foreach (var name in operators.Uncovered(string.Join('\n', sources.Scenarios)))
        {
            Fail($"demo report: {name} of the unit table occurs in no scenario");
        }

        if (failed)
        {
            return 1;
        }

        output.WriteLine(
            $"demo report: {total} chains, each reported as expected; {made} interceptors generated; "
            + "every operator and terminal of the unit table has a scenario");
        return 0;
    }

    private (int Parts, int Calls) Listed(DemoSources sources, UnitOperators operators, IReadOnlyList<string> seen)
    {
        var expected = File.ReadAllLines(Path.Join(root, "samples", "Demo", "expected.txt"));
        if (sources.Scenarios.Count != expected.Count(line => line.Length > 0))
        {
            Fail("demo report: the sources of samples/Demo and expected.txt list different scenarios");
        }

        var (total, expect) = (0, 0);
        foreach (var name in expected.Select(line => line.Split(':')[0]))
        {
            var (parts, calls) = Scenario(sources.Find(name), name, operators, seen);
            (total, expect) = (total + parts, expect + calls);
        }

        return (total, expect);
    }

    private (int Parts, int Calls) Scenario(
        DemoScenario? scenario, string name, UnitOperators operators, IReadOnlyList<string> seen)
    {
        if (scenario is null)
        {
            Fail($"demo report: scenario {name} is not in a source of samples/Demo");
            return (0, 0);
        }

        if (!Readable(scenario, operators))
        {
            return (0, 0);
        }

        var (parts, refusals, calls) = scenario.Split();
        var on = seen.Count(site => site == $"LQL0001 {scenario.At}");
        var refused = seen.Count(site => site == $"LQL0002 {scenario.At}");
        if (on != parts - refusals || refused != refusals)
        {
            Fail($"demo report: {name} ({scenario.At}): {on} intercepted, {refused} refused, expected "
                + $"{parts - refusals} and {refusals} (Shuffle parts are refused, and so are the parts after a "
                + "Shuffle)");
        }

        return (parts, calls);
    }

    private bool Readable(DemoScenario scenario, UnitOperators operators)
    {
        var unexpected = scenario.Calls.FirstOrDefault(call => !operators.Knows(call));
        if (unexpected is not null)
        {
            Fail($"demo report: scenario line {scenario.At} has an unexpected call {unexpected}; "
                + "scenario lines hold only the chain");
            return false;
        }

        if (!scenario.Refused && scenario.Calls.Contains("Shuffle"))
        {
            Fail($"demo report: scenario {scenario.Name} has a Shuffle, and Shuffle parts are refused, as are the "
                + "parts after a Shuffle; name such a scenario refused-");
            return false;
        }

        return true;
    }

    private int Totals(string on, int entries, int total, int expect)
    {
        if (entries != total)
        {
            Fail($"demo report: {entries} chains reported, the scenarios have {total} "
                + "(an unexpected extra entry; scenario lines hold only the chain)");
        }

        var generated = Path.Join(Path.GetDirectoryName(on), "gen");
        var made = Directory.Exists(generated)
            ? Directory.EnumerateFiles(generated, "*", SearchOption.AllDirectories)
                .Sum(file => Regex.Count(File.ReadAllText(file), @"InterceptsLocation\(|\[QuerySiteAttribute\("))
            : 0;
        if (made != expect)
        {
            Fail($"demo report: {made} InterceptsLocation attributes, QuerySite ones counted with them, in the "
                + $"generated sources, the intercepted chains of the report have {expect} calls");
        }

        return made;
    }

    private void Fail(string message)
    {
        error.WriteLine(message);
        failed = true;
    }
}
