using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class InstrGateChecksTests
{
    private readonly IReadOnlyList<string> names = InstrManifests.RealNames();

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(6)]
    public void LegsBuiltByTheRuleFromTheRealNamesLeaveNoProblem(int count)
    {
        var legs = InstrManifests.Legs(names, count);

        Assert.Empty(GateChecks.Problems(names, legs));
        Assert.Equal(names, GateChecks.Merge(names, legs).Select(s => s.Name));
    }

    [Fact]
    public void AnInformationalJitNameThatExpectedTxtLacksIsAProblem()
    {
        var listed = JitInformational.All.First();
        var remaining = names.Where(n => n != listed).ToList();
        var legs = InstrManifests.Legs(remaining, 4);

        var problems = GateChecks.Problems(remaining, legs);

        Mentioned(problems, listed);
        Mentioned(problems, "JIT informational list");
    }

    [Fact]
    public void NoManifestAtAllIsAProblem()
    {
        Assert.NotEmpty(GateChecks.Problems(names, []));
    }

    [Fact]
    public void AMissingLegIsNamedAndItsScenariosAreReportedNotMeasured()
    {
        var legs = InstrManifests.Legs(names, 4);
        var lost = legs[2];
        legs.RemoveAt(2);

        var problems = GateChecks.Problems(names, legs);

        Mentioned(problems, "leg 2 of 4 is missing");
        Mentioned(problems, lost.Names[0]);
    }

    [Fact]
    public void ALegIndexTwiceIsAProblemAndItsScenariosAreMeasuredTwice()
    {
        var legs = InstrManifests.Legs(names, 4);
        legs.Add(legs[1]);

        var problems = GateChecks.Problems(names, legs);

        Mentioned(problems, "leg 1 appears more than once");
        Mentioned(problems, legs[1].Names[0]);
    }

    [Fact]
    public void ANameMeasuredInTwoLegsIsAProblem()
    {
        var legs = InstrManifests.Legs(names, 4);
        var strayName = legs[1].Names[0];
        legs[0] = legs[0] with { Scenarios = [.. legs[0].Scenarios, InstrManifests.Row(strayName)] };

        var problems = GateChecks.Problems(names, legs);

        Mentioned(problems, $"{strayName} was measured more than once");
    }

    [Fact]
    public void ANameMissingFromALegIsAProblemEvenWhenTheLegSelectedItToo()
    {
        var legs = InstrManifests.Legs(names, 4);
        var dropped = legs[3].Names[0];
        var rest = legs[3];
        legs[3] = rest with { Names = rest.Names.Skip(1).ToList(), Scenarios = rest.Scenarios.Skip(1).ToList() };

        var problems = GateChecks.Problems(names, legs);

        Mentioned(problems, $"{dropped} of expected.txt was not measured");
        Mentioned(problems, "leg 3 selected names that differ");
    }

    [Fact]
    public void AForeignNameIsAProblem()
    {
        var legs = InstrManifests.Legs(names, 4);
        legs[0] = legs[0] with
        {
            Names = [.. legs[0].Names, "not-in-the-file"],
            Scenarios = [.. legs[0].Scenarios, InstrManifests.Row("not-in-the-file")],
        };

        var problems = GateChecks.Problems(names, legs);

        Mentioned(problems, "not-in-the-file was measured but is not in expected.txt");
    }

    [Fact]
    public void ALegThatMeasuredOtherScenariosThanItSelectedIsAProblem()
    {
        var legs = InstrManifests.Legs(names, 4);
        legs[1] = legs[1] with { Scenarios = legs[0].Scenarios };

        var problems = GateChecks.Problems(names, legs);

        Mentioned(problems, "leg 1 measured other scenarios than it selected");
    }

    [Fact]
    public void AnEmptyLegIsAProblem()
    {
        var legs = InstrManifests.Legs(names, 4);
        legs[2] = legs[2] with { Names = [], Scenarios = [] };

        var problems = GateChecks.Problems(names, legs);

        Mentioned(problems, "leg 2 selected no scenario");
    }

    [Fact]
    public void LegsOfDifferentCountsOrCallNumbersAreProblems()
    {
        var legs = InstrManifests.Legs(names, 4);
        legs[1] = legs[1] with { Shard = legs[1].Shard with { Count = 5 } };
        legs[2] = legs[2] with { Calls = legs[2].Calls + 1 };

        var problems = GateChecks.Problems(names, legs);

        Mentioned(problems, "do not agree on one leg count");
        Mentioned(problems, "different call counts");
    }

    [Fact]
    public void ARowWhoseRunsAreNotInTheOrderOfTheBinariesIsAProblem()
    {
        var legs = InstrManifests.Legs(names, 4);
        var row = legs[0].Scenarios[0];
        var swapped = row with { Runs = row.Runs.Reverse().ToList() };
        legs[0] = legs[0] with { Scenarios = [swapped, .. legs[0].Scenarios.Skip(1)] };

        var problems = GateChecks.Problems(names, legs);

        Mentioned(problems, row.Name);
    }

    private static void Mentioned(IEnumerable<string> problems, string text)
    {
        Assert.Contains(problems, p => p.Contains(text, StringComparison.Ordinal));
    }
}
