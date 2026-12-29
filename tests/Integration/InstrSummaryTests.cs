using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class InstrSummaryTests
{
    private const long Calls = 100;

    [Fact]
    public void ARowHoldsTheNamesTheMarkTheFourFiguresPerCallAndTheRatio()
    {
        var row = InstrManifests.Row("x-row", "zero", 50, 25);

        Assert.Equal("| x-row | zero | 3.0 | 2.0 | 0.5 | 0.2 | 0.500 |", InstrSummary.Row(row, Calls));
    }

    [Fact]
    public void TheRatioIsZeroWhenTheOffNativeAotFigureIsZero()
    {
        var row = InstrManifests.Row("x-row", "zero", 0, 0);

        Assert.EndsWith("| 0.000 |", InstrSummary.Row(row, Calls), StringComparison.Ordinal);
    }

    [Fact]
    public void TheSummaryListsTheRowsInTheOrderGivenAndFourRawLinesForEach()
    {
        var names = InstrManifests.RealNames();
        var legs = InstrManifests.Legs(names, 4);
        var rows = GateChecks.Merge(names, legs);

        var lines = InstrSummary.Build("10.0.x", legs, rows).Split('\n');

        Assert.StartsWith("### 10.0.x:", lines[0], StringComparison.Ordinal);
        Assert.Equal(names, lines.Where(l => l.StartsWith("| ", StringComparison.Ordinal)).Skip(1).Select(Cell));
        Assert.Equal(names.Count * 4, lines.Count(l => l.StartsWith("    ", StringComparison.Ordinal)));
    }

    [Fact]
    public void AListedRowWithJitOnAboveOffGetsOneInformationalLineWithTheReason()
    {
        var listed = JitInformational.All.First();
        var up = new ScenarioMeasure(listed, "zero", Runs(10, 20));
        var leg = InstrManifests.Leg([], 0, 1) with { Scenarios = [up] };

        var text = InstrSummary.Build("10.0.x", [leg], [up]);

        var line = "Informational, JIT on above off, " + JitInformational.Reason + ": " + listed + "\n";
        Assert.Contains(line, text, StringComparison.Ordinal);
    }

    [Fact]
    public void AListedRowThatIsNoLongerAboveOffIsSaidToBeAbleToLeaveTheList()
    {
        var listed = JitInformational.All.First();
        var down = new ScenarioMeasure(listed, "zero", Runs(20, 10));
        var leg = InstrManifests.Leg([], 0, 1) with { Scenarios = [down] };

        var text = InstrSummary.Build("10.0.x", [leg], [down]);

        Assert.Contains("can leave the JIT informational list: " + listed + "\n", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Informational, JIT on above off", text, StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnlistedRowAndAnInfoRowGetNoInformationalLineWhateverTheJitFiguresAre()
    {
        var unlistedUp = new ScenarioMeasure("up", "zero", Runs(10, 20));
        var infoUp = new ScenarioMeasure("noted", "info", Runs(10, 20));
        var leg = InstrManifests.Leg([], 0, 1) with { Scenarios = [unlistedUp, infoUp] };

        var text = InstrSummary.Build("10.0.x", [leg], [unlistedUp, infoUp]);

        Assert.DoesNotContain("Informational, JIT on above off", text, StringComparison.Ordinal);
        Assert.DoesNotContain("can leave the JIT informational list", text, StringComparison.Ordinal);
    }

    [Fact]
    public void EqualHostValuesAreNamedOnceAndDifferentOnesPerLeg()
    {
        var legs = InstrManifests.Legs(["a", "b", "c", "d"], 2);

        Assert.Equal("cpu-test", InstrSummary.Distinct(legs, l => l.Cpu));
        Assert.Equal("cpu-0 (legs 0); cpu-1 (legs 1)", InstrSummary.Distinct(legs, l => $"cpu-{l.Index}"));
    }

    [Fact]
    public void TheSummaryNamesTheRunThatCallsNoChainOnceForEveryBinary()
    {
        List<RunCount> first = [new("off-jit", 11, 12), new("on-jit", 13, 14), new("off-aot", 15, 16)];
        var one = new ScenarioMeasure("a", "zero", [.. first, new("on-aot", 17, 18)]);
        var other = new ScenarioMeasure("b", "zero", Runs(1, 1));
        var leg = InstrManifests.Leg([], 0, 1) with { Scenarios = [one, other] };

        var text = InstrSummary.Build("10.0.x", [leg], [one, other]);

        const string Named = "\nStart-up, Ir of a run that calls no chain, not gated here: ";
        Assert.Contains(Named + "off-jit 11, on-jit 13, off-aot 15, on-aot 17\n", text, StringComparison.Ordinal);
    }

    private static string Cell(string line)
    {
        return line.Split('|', StringSplitOptions.TrimEntries)[1];
    }

    private static List<RunCount> Runs(long offJit, long onJit)
    {
        return [new("off-jit", 0, offJit), new("on-jit", 0, onJit), new("off-aot", 0, 1), new("on-aot", 0, 1)];
    }
}
