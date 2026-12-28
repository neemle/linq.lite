using System.Globalization;
using System.Text.Json;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UpstreamSummaryTests : IDisposable
{
    private static readonly UpstreamHead Head = new("main", "aaa", "bbb", "11.0.100", "0.1.0-preview", "ccc");

    private static readonly UpstreamBuildResult Built = new(true, []);

    private static readonly UpstreamSites Sites =
        new(10, 4, new Dictionary<string, int> { ["QuerySyntax"] = 1, ["NoTerminal"] = 5 }, 9);

    private readonly UpstreamWorkspace workspace = new();

    [Fact]
    public void TheFirstLinesAreFixedAndTheListsFollow()
    {
        var on = new UpstreamTally(7, 3, new Dictionary<string, int> { ["host ended"] = 2, ["Stress mode only"] = 8 });
        var off = new UpstreamTally(11, 1, new Dictionary<string, int> { ["Stress mode only"] = 8 });
        UpstreamFailure[] failures = [new("N.C.A", "defect LINQ-1"), new("N.C.B", "UNCLASSIFIED")];
        var tests = new UpstreamComparison(on, off, 1, failures, ["N.C.C"], [], ["N.C.D"]);

        var lines = Lines(new UpstreamResult(Head, new UpstreamBuilds(Built, Built, Sites), tests));

        string[] expected =
        [
            "upstream-linq main: dotnet/runtime aaa, dotnet/arcade bbb, SDK 11.0.100, package 0.1.0-preview, "
                + "repository ccc",
            "call sites: 10 total, 4 intercepted, 6 not intercepted (NoTerminal 5, QuerySyntax 1), "
                + "9 InterceptsLocation attributes",
            "tests with the generator on: 7 passed, 3 failed, 10 not run (Stress mode only 8, host ended 2)",
            "tests with the generator off: 11 passed, 1 failed, 8 not run (Stress mode only 8)",
            "failed only with the generator on: 2, 1 UNCLASSIFIED",
            "- [defect LINQ-1] N.C.A",
            "- [UNCLASSIFIED] N.C.B",
            "failed with the generator on and off: 1",
            "- N.C.C",
            "failed only with the generator off: 0",
            "classified, but no longer failing: 1",
            "- N.C.D",
        ];
        Assert.Equal(expected, lines);
    }

    [Theory]
    [InlineData(200, 200, null)]
    [InlineData(201, 200, "- and 2 more, in result.json")]
    [InlineData(500, 200, "- and 301 more, in result.json")]
    public void AListIsCutAtTwoHundredLinesAndSaysHowManyAreLeft(int count, int shown, string? last)
    {
        var tally = new UpstreamTally(0, count, new Dictionary<string, int>());
        var names = Enumerable.Range(0, count).Select(i => $"N.C.M{i:000}").ToList();
        var tests = new UpstreamComparison(tally, tally, 0, [], names, [], []);

        var lines = Lines(new UpstreamResult(Head, new UpstreamBuilds(Built, Built, Sites), tests));

        var listed = lines.Where(line => line.StartsWith("- ", StringComparison.Ordinal)).ToList();
        Assert.Equal(shown, listed.Count);
        Assert.Equal(last ?? "- N.C.M199", listed[^1]);
        Assert.Contains($"failed with the generator on and off: {count}", lines);
    }

    [Fact]
    public void TextOfATestCannotLeaveItsLineOrGiveTheRunnerACommand()
    {
        var tally = new UpstreamTally(0, 1, new Dictionary<string, int> { ["a\n```\n::error::b"] = 1 });
        var tests = new UpstreamComparison(tally, tally, 0, [], ["x\r\n```\n##[add-path]y"], [], []);

        var lines = Lines(new UpstreamResult(Head, new UpstreamBuilds(Built, Built, Sites), tests));

        Assert.DoesNotContain(lines, line => line.StartsWith("```", StringComparison.Ordinal));
        Assert.DoesNotContain(lines, line => line.StartsWith("::", StringComparison.Ordinal));
        Assert.DoesNotContain(lines, line => line.Contains("##[", StringComparison.Ordinal));
    }

    [Fact]
    public void ABrokenBuildIsTheHeadlineAndTheReasonWhyNoTestRan()
    {
        var broken = new UpstreamBuildResult(false, ["error CS0001: no"]);

        var lines = Lines(new UpstreamResult(Head, new UpstreamBuilds(Built, broken, Sites), null));

        const string problem = "DEFECT: the generator breaks the build";
        Assert.Equal(problem, lines[0]);
        Assert.StartsWith("upstream-linq main:", lines[1]);
        Assert.Equal($"tests with the generator on: not run: {problem}", lines[3]);
        Assert.Equal($"tests with the generator off: not run: {problem}", lines[4]);
        Assert.Equal("- error CS0001: no", lines[5]);
    }

    [Fact]
    public void AMeasuredRunIsPublishedToTheJobSummaryAndToTheResultFile()
    {
        var summary = Path.Join(workspace.Root, "summary.md");
        workspace.Variables["GITHUB_STEP_SUMMARY"] = summary;
        workspace.Results["on"] = [new("N.C.A", TimeSpan.FromSeconds(1), "Failed", "no")];

        Assert.Equal(0, workspace.Run("release/10.0"));

        var text = File.ReadAllText(summary);
        Assert.Contains($"repository {UpstreamWorkspace.RepositorySha}", text);
        Assert.Contains("tests with the generator on: 0 passed, 1 failed, 0 not run", text);
        Assert.Contains("- [UNCLASSIFIED] N.C.A", text);
        Assert.EndsWith(text, workspace.Output);
        using var result = JsonDocument.Parse(File.ReadAllText(Path.Join(workspace.Work, "result.json")));
        var root = result.RootElement;
        Assert.Equal(UpstreamWorkspace.RuntimeSha, root.GetProperty("Head").GetProperty("Runtime").GetString());
        Assert.Equal(10, root.GetProperty("Builds").GetProperty("Sites").GetProperty("Total").GetInt32());
        Assert.Equal(1, root.GetProperty("Tests").GetProperty("Unclassified").GetInt32());
        Assert.Equal("N.C.A", root.GetProperty("Tests").GetProperty("OnlyOn")[0].GetProperty("Name").GetString());
    }

    [Fact]
    public void TheTwoRunsUseTheBuiltOutputTheFilterOfUpstreamAndALimit()
    {
        workspace.Run("release/10.0");

        var runs = workspace.Steps.Where(step => step.Arguments[0] == "test").ToList();
        Assert.Equal(2, runs.Count);
        Assert.All(runs, run =>
        {
            Assert.Equal(TimeSpan.FromMinutes(30), run.Limit);
            Assert.Equal(workspace.Glue, run.Directory);
            Assert.Contains("--no-build", run.Arguments);
            Assert.Contains("category!=OuterLoop&category!=failing", run.Arguments);
        });
        Assert.Contains(Path.Join(workspace.Work, "off", "artifacts"), runs[0].Arguments);
        Assert.Contains(Path.Join(workspace.Work, "on", "artifacts"), runs[1].Arguments);
    }

    [Theory]
    [InlineData(ProcessRunner.LimitExitCode, "", "time limit")]
    [InlineData(1, "Test Run Aborted.", "host ended")]
    public void ATestStepThatEndsEarlyIsNamedInTheSummaryAndBothCarryASessionLimit(int exit, string text, string cause)
    {
        workspace.Results["off"] =
        [
            new("N.C.A", TimeSpan.FromSeconds(1), TrxCase.Passed),
            new("N.C.B", TimeSpan.FromSeconds(1), TrxCase.Passed),
        ];
        workspace.Answer = step => CutShort(step, "on", exit, text);

        Assert.Equal(0, workspace.Run("release/10.0"));

        Assert.Contains($"tests with the generator on: 1 passed, 0 failed, 1 not run ({cause} 1)", workspace.Output);
        Assert.Contains("tests with the generator off: 2 passed, 0 failed, 0 not run", workspace.Output);
        var runs = workspace.Steps.Where(step => step.Arguments[0] == "test").ToList();
        Assert.Equal(2, runs.Count);
        Assert.All(runs, run =>
        {
            const string setting = "RunConfiguration.TestSessionTimeout=";
            var given = Assert.Single(run.Arguments, argument => argument.StartsWith(setting, StringComparison.Ordinal));
            var session = TimeSpan.FromMilliseconds(int.Parse(given[setting.Length..], CultureInfo.InvariantCulture));
            Assert.InRange(session, TimeSpan.FromMinutes(1), run.Limit!.Value - TimeSpan.FromMinutes(1));
        });
    }

    [Fact]
    public void WhenBothRunsAreCutTheCountOfTheNotRunIsSaidToBeALowerBound()
    {
        workspace.Answer = step => CutShort(step, "off", ProcessRunner.LimitExitCode, "")
            ?? CutShort(step, "on", ProcessRunner.LimitExitCode, "");

        Assert.Equal(0, workspace.Run("release/10.0"));

        const string line = "1 passed, 0 failed, at least 0 not run (time limit 0)";
        Assert.Contains("tests with the generator on: " + line, workspace.Output);
        Assert.Contains("tests with the generator off: " + line, workspace.Output);
        using var result = JsonDocument.Parse(File.ReadAllText(Path.Join(workspace.Work, "result.json")));
        var tests = result.RootElement.GetProperty("Tests");
        Assert.True(tests.GetProperty("On").GetProperty("NotRunIsLowerBound").GetBoolean());
        Assert.True(tests.GetProperty("Off").GetProperty("NotRunIsLowerBound").GetBoolean());
    }

    [Theory]
    [InlineData("off")]
    [InlineData("on")]
    public void ARunWithoutAnyResultIsPublishedAndIsAFailureOfTheTool(string mode)
    {
        workspace.Results.Remove(mode);

        var failure = Assert.Throws<ToolFailure>(() => workspace.Run("release/10.0"));

        Assert.Contains("a test run gave no result", failure.Message);
        Assert.Contains($"tests with the generator {mode}: 0 passed, 0 failed", workspace.Output);
        Assert.True(File.Exists(Path.Join(workspace.Work, "result.json")));
    }

    [Theory]
    [InlineData("", "", true)]
    [InlineData(" M global.json\n", " M global.json\n", true)]
    [InlineData("", "?? new.txt\n", false)]
    [InlineData(" M global.json\n", "", false)]
    public void OnlyAWorkingTreeThatDiffersFromBeforeTheRunIsAFailure(string before, string after, bool same)
    {
        workspace.Answer = step => step.Arguments[0] == "status"
            ? new ProcessResult(0, workspace.Steps.Count == 1 ? before : after, "")
            : null;

        if (same)
        {
            Assert.Equal(0, workspace.Run("release/10.0"));
            return;
        }

        var failure = Assert.Throws<ToolFailure>(() => workspace.Run("release/10.0"));
        Assert.Contains("changed the working tree", failure.Message);
    }

    public void Dispose()
    {
        workspace.Dispose();
    }

    // The test step of one side writes its results and ends before its last test.
    private ProcessResult? CutShort(UpstreamStep step, string side, int exit, string text)
    {
        var folder = Path.Join(workspace.Work, side);
        if (step.Arguments[0] != "test" || !step.Arguments.Contains(folder))
        {
            return null;
        }

        workspace.WriteResults(folder);
        return new ProcessResult(exit, text, "");
    }

    private static string[] Lines(UpstreamResult result)
    {
        var lines = UpstreamSummary.Text(result).Split('\n');
        Assert.Equal("```text", lines[0]);
        Assert.Equal(["```", ""], lines[^2..]);
        return lines[1..^2];
    }
}
