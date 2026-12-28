using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UpstreamCompareTests : IDisposable
{
    private static readonly Dictionary<string, string> NoTable = [];

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("upstream-compare-");

    [Fact]
    public void TheFailuresOfTwoFilesAreSplitIntoTheThreeLists()
    {
        var off = Read("off", [Pass("N.C.On"), Fail("N.C.Both"), Fail("N.C.Off"), Pass("N.C.Fine")]);
        var on = Read("on", [Fail("N.C.On"), Fail("N.C.Both"), Pass("N.C.Off"), Pass("N.C.Fine")]);

        var tests = UpstreamComparison.Of(off, on, NoTable);

        Assert.Equal([new UpstreamFailure("N.C.On", "UNCLASSIFIED")], tests.OnlyOn);
        Assert.Equal(1, tests.Unclassified);
        Assert.Equal(["N.C.Both"], tests.Both);
        Assert.Equal(["N.C.Off"], tests.OnlyOff);
        Assert.Equal((2, 2), (tests.On.Passed, tests.On.Failed));
        Assert.Equal((2, 2), (tests.Off.Passed, tests.Off.Failed));
        Assert.Empty(tests.On.NotRun);
    }

    [Fact]
    public void TheoryCasesOfOneNameAreCountedAndNotMerged()
    {
        const string name = "N.C.T(source: [1, 2, 3, ...])";
        var off = Read("off", [Fail(name), Pass(name), Pass(name), Fail("N.C.A"), Fail("N.C.A")]);
        var on = Read("on", [Fail(name), Fail(name), Fail(name), Fail("N.C.A"), Pass("N.C.A")]);

        var tests = UpstreamComparison.Of(off, on, NoTable);

        Assert.Equal([name, name], tests.OnlyOn.Select(failure => failure.Name));
        Assert.Equal(["N.C.A", name], tests.Both);
        Assert.Equal(["N.C.A"], tests.OnlyOff);
    }

    [Fact]
    public void AResultThatDidNotRunNeedsNoDurationAndIsCountedByTheFirstLineOfItsReason()
    {
        TrxCase[] cases =
        [
            Pass("N.C.A"),
            Skip("N.C.B", "Stress mode only\nmore"),
            Skip("N.C.C", "Stress mode only"),
            Skip("N.C.D", ""),
        ];

        var run = Read("on", cases);
        var tally = UpstreamTally.Of(run, run);

        Assert.All(run.Cases.Skip(1), c => Assert.Equal(TimeSpan.Zero, c.Duration));
        Assert.Equal((1, 0), (tally.Passed, tally.Failed));
        Assert.Equal(2, tally.NotRun.Count);
        Assert.Equal(2, tally.NotRun["Stress mode only"]);
        Assert.Equal(1, tally.NotRun["no reason given"]);
    }

    [Theory]
    [InlineData("Passed")]
    [InlineData("Failed")]
    [InlineData(null)]
    public void AResultThatRanWithoutADurationIsStillRefused(string? outcome)
    {
        var path = TrxFixture.Write(folder.FullName, "a.trx", [Skip("N.C.A", "")]);
        var written = outcome is null ? "" : $"outcome=\"{outcome}\"";
        File.WriteAllText(path, File.ReadAllText(path).Replace("outcome=\"NotExecuted\"", written));

        var failure = Assert.Throws<ToolFailure>(() => TrxReader.Read(path));

        Assert.Contains("duration", failure.Message);
    }

    [Fact]
    public void TheFirstLineOfTheMessageOfAFailureIsRead()
    {
        var path = TrxFixture.Write(
            folder.FullName,
            "a.trx",
            [new TrxCase("N.C.A", TimeSpan.FromSeconds(1), "Failed", "Assert.Equal() Failure\nExpected: 1")]);

        var read = TrxReader.Read(path).Cases.Single();

        Assert.Equal(new TrxCase("N.C.A", TimeSpan.FromSeconds(1), "Failed", "Assert.Equal() Failure"), read);
    }

    [Theory]
    [InlineData(ProcessRunner.LimitExitCode, "", "time limit")]
    [InlineData(1, "Aborting test run: test run timeout of 1 milliseconds exceeded.\nTest Run Aborted.", "time limit")]
    [InlineData(1, "The active test run was aborted. Reason: Test host process crashed", "host ended")]
    [InlineData(1, "Test Run Aborted.", "host ended")]
    [InlineData(1, "Test Run Failed.", null)]
    [InlineData(0, "", null)]
    public void ARunThatEndedEarlyIsNamedByItsCause(int code, string output, string? cut)
    {
        Assert.Equal(cut, UpstreamRun.CutOf(new ProcessResult(code, output, "")));
        Assert.Equal(cut, UpstreamRun.CutOf(new ProcessResult(code, "", output)));
    }

    [Fact]
    public void TheTestsOfTheOtherRunThatACutRunDoesNotHoldDidNotRun()
    {
        var off = new UpstreamRun([Pass("N.C.A"), Pass("N.C.B"), Pass("N.C.B"), Pass("N.C.C")], null);
        var on = new UpstreamRun([Pass("N.C.A"), Pass("N.C.B")], "host ended");

        var tests = UpstreamComparison.Of(off, on, NoTable);

        Assert.Equal(2, tests.On.NotRun["host ended"]);
        Assert.Empty(tests.Off.NotRun);
    }

    [Fact]
    public void AClassifiedFailureCarriesItsClassAndARowThatNoLongerFailsIsNamed()
    {
        var table = new Dictionary<string, string>
        {
            ["N.C.Exact(x: 1)"] = "defect LINQ-1",
            ["N.C.Theory"] = "reference internals: the type of the enumerator",
            ["N.C.Gone"] = "defect LINQ-2",
        };
        var off = new UpstreamRun([], null);
        TrxCase[] cases = [Fail("N.C.Exact(x: 1)"), Fail("N.C.Exact(x: 2)"), Fail("N.C.Theory(x: 1)")];

        var whole = UpstreamComparison.Of(off, new UpstreamRun(cases, null), table);
        var cut = UpstreamComparison.Of(off, new UpstreamRun(cases, "time limit"), table);

        string[] classes = ["defect LINQ-1", "UNCLASSIFIED", "reference internals: the type of the enumerator"];
        Assert.Equal(classes, whole.OnlyOn.Select(failure => failure.Class));
        Assert.Equal(1, whole.Unclassified);
        Assert.Equal(["N.C.Gone"], whole.NoLongerFailing);
        Assert.Empty(cut.NoLongerFailing);
    }

    [Fact]
    public void ARowWhoseTestDidNotRunWithTheGeneratorOnIsNotSaidToNoLongerFail()
    {
        var table = new Dictionary<string, string>
        {
            ["N.C.Skipped"] = "defect LINQ-1",
            ["N.C.Theory"] = "defect LINQ-2",
            ["N.C.Fixed"] = "defect LINQ-3",
        };
        TrxCase[] cases = [Skip("N.C.Skipped", "later"), Pass("N.C.Theory(x: 1)"), Skip("N.C.Theory(x: 2)", "later")];

        var on = new UpstreamRun([.. cases, Pass("N.C.Fixed")], null);
        var tests = UpstreamComparison.Of(new UpstreamRun([], null), on, table);

        Assert.Equal(["N.C.Fixed"], tests.NoLongerFailing);
    }

    [Fact]
    public void EveryRowOfTheCommittedTableIsADefectWithItsItemOrOneLineOnReferenceInternals()
    {
        Assert.All(
            UpstreamClassified.Table.Values,
            text => Assert.Matches(@"\A(defect LINQ-[1-9][0-9]*|reference internals: [^\r\n]+)\z", text));
    }

    public void Dispose()
    {
        folder.Delete(recursive: true);
    }

    private static TrxCase Pass(string name) => new(name, TimeSpan.FromSeconds(1), "Passed");

    private static TrxCase Fail(string name) => new(name, TimeSpan.FromSeconds(1), "Failed", "no");

    private static TrxCase Skip(string name, string reason) => new(name, TimeSpan.Zero, "NotExecuted", reason);

    private UpstreamRun Read(string name, TrxCase[] cases) =>
        new(TrxReader.Read(TrxFixture.Write(folder.FullName, name + ".trx", cases)).Cases, null);
}
