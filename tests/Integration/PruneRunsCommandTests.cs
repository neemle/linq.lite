using System.Globalization;
using System.Text.RegularExpressions;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class PruneRunsCommandTests
{
    private const string Now = "2026-12-22T12:00:00Z";

    private const string Unexpected = "the calls of the stub gh were not as expected";

    private static readonly string[] Scenario =
    [
        "2026-12-22T10:00:00Z 101 completed 10 CI",
        "2026-12-21T10:00:00Z 102 completed 10 CI",
        "2026-12-20T10:00:00Z 103 completed 10 CI",
        "2026-12-19T13:00:00Z 104 completed 10 CI",
        "2026-12-18T10:00:00Z 105 completed 10 CI",
        "2026-12-10T10:00:00Z 106 completed 10 CI",
        "2026-12-22T11:00:00Z 201 completed 20 Dependency pins",
        "2026-12-22T09:00:00Z 202 completed 20 Dependency pins",
        "2026-12-22T08:00:00Z 203 completed 20 Dependency pins",
        "2026-12-22T07:00:00Z 204 completed 20 Dependency pins",
        "2026-12-22T06:00:00Z 205 completed 20 Dependency pins",
        "2026-12-01T06:00:00Z 206 completed 20 Dependency pins",
        "2026-12-01T00:00:00Z 301 completed 30 CodeQL",
        "2026-11-30T00:00:00Z 302 completed 30 CodeQL",
        "2026-11-29T00:00:00Z 303 completed 30 CodeQL",
        "2025-11-01T00:00:00Z 401 completed 40 Rare",
        "2025-10-01T00:00:00Z 402 completed 40 Rare",
    ];

    private static readonly long[] ScenarioDeletes = [105, 106, 206, 303];

    [Fact]
    public void RunsInsideTheWindowAreKeptAndOnlyOldRunsBeyondTheNewestKeepAreDeleted()
    {
        var result = Run(Scenario, dryRun: true);

        Assert.Equal(0, result.Exit);
        Assert.Equal(["105", "106", "206", "303"], Ids(result.Out, "would delete"));
    }

    [Fact]
    public void ThePlanOfOneWorkflowIsTheSameBesideALargeFrequentWorkflowAndInAnyListOrder()
    {
        string[] ci = [.. Scenario.Take(6)];
        string[] today = [.. Enumerable.Range(0, 30).Select(i => Hot($"2026-12-22T11:{59 - i:00}:00Z", 1000 + i))];
        string[] old = [.. Enumerable.Range(0, 10).Select(i => Hot($"2026-11-{10 + i:00}T00:00:00Z", 1100 + i))];

        var alone = Run(ci, dryRun: true);
        var beside = Run([.. today, .. ci, .. old], dryRun: true);
        var reversed = Run([.. ci.Reverse(), .. old.Reverse(), .. today.Reverse()], dryRun: true);

        string[] oldIds = ["1100", "1101", "1102", "1103", "1104", "1105", "1106", "1107", "1108", "1109"];
        string[] expected = [.. new[] { "105", "106" }.Concat(oldIds).Order(StringComparer.Ordinal)];
        Assert.Equal(["105", "106"], Ids(alone.Out, "would delete"));
        Assert.Equal(expected, Ids(beside.Out, "would delete"));
        Assert.Equal(expected, Ids(reversed.Out, "would delete"));
    }

    [Fact]
    public void ARunExactlyTheWindowOldIsNotProtectedAndOneCreatedASecondLaterIs()
    {
        string[] runs =
        [
            "2026-12-22T11:59:59Z 501 completed 10 CI",
            "2026-12-19T12:00:01Z 502 completed 10 CI",
            "2026-12-19T12:00:00Z 503 completed 10 CI",
            "2026-12-19T11:59:59Z 504 completed 10 CI",
        ];

        var result = Run(runs, dryRun: true, "KEEP=1");

        Assert.Equal(["503", "504"], Ids(result.Out, "would delete"));
    }

    [Theory]
    [InlineData("2024-03-01T00:00:00Z", 7, "2024-02-23T00:00:01Z", "2024-02-23T00:00:00Z")]
    [InlineData("2000-03-01T00:00:00Z", 1, "2000-02-29T00:00:01Z", "2000-02-29T00:00:00Z")]
    [InlineData("2100-03-01T00:00:00Z", 1, "2100-02-28T00:00:01Z", "2100-02-28T00:00:00Z")]
    [InlineData("2026-03-01T00:00:00Z", 1, "2026-02-28T00:00:01Z", "2026-02-28T00:00:00Z")]
    [InlineData("2026-12-01T00:00:00Z", 1, "2026-11-30T00:00:01Z", "2026-11-30T00:00:00Z")]
    [InlineData("2027-01-01T00:00:00Z", 1, "2026-12-31T00:00:01Z", "2026-12-31T00:00:00Z")]
    [InlineData("2027-01-01T00:00:00Z", 8, "2026-12-24T00:00:01Z", "2026-12-24T00:00:00Z")]
    [InlineData("2027-01-01T05:06:07Z", 2, "2026-12-30T05:06:08Z", "2026-12-30T05:06:07Z")]
    public void TheWindowIsCountedInCalendarDaysAcrossLeapDaysMonthEndsAndTheYearBoundary(
        string now, int days, string justInside, string exactlyTheWindow)
    {
        string[] runs =
        [
            $"{now} 11 completed 10 CI",
            $"{justInside} 12 completed 10 CI",
            $"{exactlyTheWindow} 13 completed 10 CI",
        ];

        var result = Run(runs, dryRun: true, "KEEP=1", $"NOW_UTC={now}", $"WINDOW_DAYS={days}");

        Assert.Equal(["13"], Ids(result.Out, "would delete"));
    }

    [Fact]
    public void WithoutOverridesTheAnnouncedKeepAndWindowDecideTheRuns()
    {
        var announced = Regex.Match(
            Run([], dryRun: true, "KEEP=", "WINDOW_DAYS=").Out,
            @"keep: (\d+) per workflow, window: (\d+) days, as of " + Now);
        Assert.True(announced.Success);
        var keep = int.Parse(announced.Groups[1].Value, CultureInfo.InvariantCulture);
        var days = int.Parse(announced.Groups[2].Value, CultureInfo.InvariantCulture);
        Assert.Equal((20, 7), (keep, days));
        var now = DateTime.Parse(Now, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal);
        var newest = Enumerable.Range(1, keep).Select(i => $"{Stamp(now.AddMinutes(-i))} {i} completed 10 CI");
        string[] older =
        [
            $"{Stamp(now.AddDays(-days).AddSeconds(1))} 5001 completed 10 CI",
            $"{Stamp(now.AddDays(-days))} 5002 completed 10 CI",
            $"{Stamp(now.AddDays(-days - 30))} 5003 completed 10 CI",
        ];

        var result = Run([.. newest, .. older], dryRun: true, "KEEP=", "WINDOW_DAYS=");

        Assert.Equal(["5002", "5003"], Ids(result.Out, "would delete"));
    }

    [Fact]
    public void WithoutAnInstantTheCurrentTimeIsUsedAndNothingDependsOnTodaysDate()
    {
        string[] runs =
        [
            "2999-01-01T00:00:00Z 21 completed 10 CI",
            "2000-01-02T00:00:00Z 22 completed 10 CI",
            "2000-01-01T00:00:00Z 23 completed 10 CI",
        ];

        var result = Run(runs, dryRun: true, "KEEP=0", "NOW_UTC=");

        Assert.Equal(["22", "23"], Ids(result.Out, "would delete"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheRunningRunAndEveryRunThatIsNotCompletedAreNeverDeleted(bool dryRun)
    {
        string[] runs =
        [
            "2026-12-22T11:00:00Z 701 completed 10 CI",
            "2026-11-01T00:00:00Z 702 in_progress 10 CI",
            "2026-10-30T00:00:00Z 703 queued 10 CI",
            "2026-10-29T00:00:00Z 704 waiting 10 CI",
            "2026-10-28T00:00:00Z 705 requested 10 CI",
            "2026-10-27T00:00:00Z 706 pending 10 CI",
            "2026-10-26T00:00:00Z 707 weird_state 10 CI",
            "2026-10-25T00:00:00Z 708 completed 10 CI",
            "2026-10-24T00:00:00Z 709 completed 10 CI",
        ];

        var result = Run(runs, dryRun, "KEEP=1", "WINDOW_DAYS=1", "GITHUB_RUN_ID=708");

        Assert.Equal(0, result.Exit);
        string[] none = [];
        long[] deleted = dryRun ? [] : [709];
        Assert.Equal(dryRun ? ["709"] : none, Ids(result.Out, "would delete"));
        Assert.True(Deleted(result).SequenceEqual(deleted), Unexpected);
        Assert.Contains("kept 707 (weird_state)", result.Out, StringComparison.Ordinal);
        Assert.Contains("kept 708 (completed)", result.Out, StringComparison.Ordinal);
        Assert.Contains("deleted: 1, kept running or queued: 7", result.Out, StringComparison.Ordinal);
    }

    [Fact]
    public void ARunThatIsNotCompletedCountsTowardTheNewestKeepOfItsWorkflow()
    {
        string[] runs =
        [
            "2026-12-22T11:00:00Z 801 in_progress 10 CI",
            "2026-11-01T00:00:00Z 802 completed 10 CI",
        ];

        var result = Run(runs, dryRun: true, "KEEP=1", "WINDOW_DAYS=1");

        Assert.Equal(["802"], Ids(result.Out, "would delete"));
    }

    [Fact]
    public void ADryRunReportsTheIdsARealRunDeletesAndMakesNoDeleteCall()
    {
        var dry = Run(Scenario, dryRun: true);
        var real = Run(Scenario, dryRun: false);

        Assert.Equal(["105", "106", "206", "303"], Ids(dry.Out, "would delete"));
        Assert.True(Deleted(dry).Count == 0, Unexpected);
        Assert.True(Deleted(real).Order().SequenceEqual(ScenarioDeletes), Unexpected);
        Assert.Equal(["105", "106", "206", "303"], Ids(real.Out, "deleted"));
    }

    [Fact]
    public void ANotFoundIsAlreadyGoneAndTheRemainingDeletesContinue()
    {
        var stub = new StubRuns(StubRuns.Page(Scenario)) { NotFound = ["105"] };

        var result = Execute(stub, dryRun: false);

        Assert.Equal(0, result.Exit);
        Assert.Contains("already gone 105", result.Out, StringComparison.Ordinal);
        Assert.True(Deleted(result).Order().SequenceEqual(ScenarioDeletes), Unexpected);
        Assert.Contains("workflow 10 CI: listed 6, kept 4, deleted 1, already gone 1", Out(result));
        Assert.Contains("deleted: 3, kept running or queued: 0", Out(result));
    }

    [Fact]
    public void AnotherDeleteErrorIsPrintedAndNoDeleteFollowsTheFailedOne()
    {
        var stub = new StubRuns(StubRuns.Page(Scenario)) { Failing = ["206"] };

        var result = Execute(stub, dryRun: false);

        Assert.NotEqual(0, result.Exit);
        Assert.Contains("delete 206 failed: gh: Server Error (HTTP 500)", result.Err, StringComparison.Ordinal);
        Assert.True(Deleted(result).SequenceEqual([105, 106, 206]), Unexpected);
    }

    [Fact]
    public void AFailingListingExitsWithAMessageAndDeletesNothing()
    {
        var stub = new StubRuns(StubRuns.Page(Scenario)) { ListingFails = true };

        var result = Execute(stub, dryRun: false);

        Assert.NotEqual(0, result.Exit);
        Assert.Contains("listing runs failed", result.Err, StringComparison.Ordinal);
        Assert.True(result.Calls.SequenceEqual([StubRuns.ListCall]), Unexpected);
    }

    [Fact]
    public void EveryWorkflowGetsALineWhoseCountsAddUpAndTheIdsAndTheTotalsStayOnTheirLines()
    {
        var result = Run(Scenario, dryRun: true);

        Assert.Contains("keep: 2 per workflow, window: 3 days, as of " + Now, Out(result));
        Assert.Contains("workflow 10 CI: listed 6, kept 4, deleted 2, already gone 0", Out(result));
        Assert.Contains("workflow 20 Dependency pins: listed 6, kept 5, deleted 1, already gone 0", Out(result));
        Assert.Contains("workflow 30 CodeQL: listed 3, kept 2, deleted 1, already gone 0", Out(result));
        Assert.Contains("workflow 40 Rare: listed 2, kept 2, deleted 0, already gone 0", Out(result));
        Assert.Contains("would delete 105 2026-12-18T10:00:00Z", Out(result));
        Assert.Contains("deleted: 4, kept running or queued: 0", Out(result));
    }

    [Theory]
    [InlineData("{\"workflow_runs\":[]}")]
    [InlineData("{\"workflow_runs\":[]}\n{\"workflow_runs\":[]}\n\n")]
    [InlineData("")]
    public void AnEmptyListingDeletesNothingAndEndsWithTheTotalsLine(string listing)
    {
        var result = Execute(new StubRuns(listing), dryRun: false);

        Assert.Equal(0, result.Exit);
        Assert.True(result.Calls.SequenceEqual([StubRuns.ListCall]), Unexpected);
        Assert.Contains("deleted: 0, kept running or queued: 0", Out(result));
    }

    [Fact]
    public void EveryPageOfTheListingIsRead()
    {
        var pages = StubRuns.Page(Scenario.Take(3)) + StubRuns.Page(Scenario.Skip(3));

        var result = Execute(new StubRuns(pages), dryRun: true);

        Assert.Equal(["105", "106", "206", "303"], Ids(result.Out, "would delete"));
    }

    [Theory]
    [InlineData("{\"id\":101,\"status\":\"completed\",\"workflow_id\":10,\"name\":\"CI\"}")]
    [InlineData("{\"created_at\":\"2026-12-22\",\"id\":101,\"status\":\"completed\",\"workflow_id\":10,\"name\":\"\"}")]
    [InlineData("{\"created_at\":\"2026-13-22T10:00:00Z\",\"id\":101,\"status\":\"completed\",\"workflow_id\":10,"
        + "\"name\":\"CI\"}")]
    [InlineData("{\"created_at\":\"2026-02-30T10:00:00Z\",\"id\":101,\"status\":\"completed\",\"workflow_id\":10,"
        + "\"name\":\"CI\"}")]
    [InlineData("{\"created_at\":\"2100-02-29T10:00:00Z\",\"id\":101,\"status\":\"completed\",\"workflow_id\":10,"
        + "\"name\":\"CI\"}")]
    [InlineData("{\"created_at\":\"2026-04-31T10:00:00Z\",\"id\":101,\"status\":\"completed\",\"workflow_id\":10,"
        + "\"name\":\"CI\"}")]
    [InlineData("{\"created_at\":\"2026-12-22T10:00:00Z\",\"id\":101,\"status\":\"completed\",\"workflow_id\":10}")]
    [InlineData("{\"created_at\":\"2026-12-22T24:00:00Z\",\"id\":101,\"status\":\"completed\",\"workflow_id\":10,"
        + "\"name\":\"CI\"}")]
    [InlineData("{\"created_at\":\"2026-12-22T10:60:00Z\",\"id\":101,\"status\":\"completed\",\"workflow_id\":10,"
        + "\"name\":\"CI\"}")]
    [InlineData("{\"created_at\":\"2026-12-22T10:00:00Z\",\"id\":\"101\",\"status\":\"completed\",\"workflow_id\":10,"
        + "\"name\":\"CI\"}")]
    [InlineData("{\"created_at\":\"2026-12-22T10:00:00Z\",\"id\":1.5,\"status\":\"completed\",\"workflow_id\":10,"
        + "\"name\":\"CI\"}")]
    [InlineData("{\"created_at\":\"2026-12-22T10:00:00Z\",\"id\":-1,\"status\":\"completed\",\"workflow_id\":10,"
        + "\"name\":\"CI\"}")]
    [InlineData("{\"created_at\":\"2026-12-22T10:00:00Z\",\"id\":101,\"status\":null,\"workflow_id\":10,"
        + "\"name\":\"CI\"}")]
    [InlineData("{\"created_at\":\"2026-12-22T10:00:00Z\",\"id\":101,\"status\":\"com pleted\",\"workflow_id\":10,"
        + "\"name\":\"CI\"}")]
    [InlineData("{\"created_at\":\"2026-12-22T10:00:00Z\",\"id\":101,\"status\":\"completed\",\"workflow_id\":\"ten\","
        + "\"name\":\"CI\"}")]
    [InlineData("{\"created_at\":\"2026-12-22T10:00:00Z\",\"id\":101,\"status\":\"completed\",\"workflow_id\":10,"
        + "\"name\":5}")]
    [InlineData("7")]
    [InlineData("garbage")]
    [InlineData("{\"created_at\":\"2026-12-22T10:00:00Z\"")]
    public void ARunThatDoesNotParseStopsTheCommandBeforeAnyDelete(string bad)
    {
        const string Old = "{\"created_at\":\"2026-11-01T00:00:00Z\",\"id\":1,\"status\":\"completed\","
            + "\"workflow_id\":10,\"name\":\"CI\"}";
        var stub = new StubRuns($"{{\"workflow_runs\":[{Old},{Old},{bad}]}}");

        var result = Execute(stub, dryRun: false, "KEEP=1", "WINDOW_DAYS=1");

        Assert.NotEqual(0, result.Exit);
        Assert.Contains("nothing is deleted", result.Err, StringComparison.Ordinal);
        Assert.True(result.Calls.SequenceEqual([StubRuns.ListCall]), Unexpected);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ANameWithALineBreakStaysOneQuotedLineAndForgesNoRun(bool dryRun)
    {
        string[] runs =
        [
            "2026-12-22T10:00:00Z 101 completed 10 CI",
            "2026-12-01T00:00:00Z 102 completed 10 CI\n2026-01-01T00:00:00Z 999 completed 10 \"CI\"",
        ];

        var result = Run(runs, dryRun, "KEEP=0", "WINDOW_DAYS=30");

        Assert.Equal(0, result.Exit);
        Assert.Empty(Deleted(result));
        var older = Run(runs, dryRun, "KEEP=1", "WINDOW_DAYS=1");
        Assert.True(Deleted(older).SequenceEqual(dryRun ? [] : [102]), Unexpected);
        Assert.Equal(["102"], Ids(older.Out, dryRun ? "would delete" : "deleted"));
        Assert.Contains("workflow 10 CI: listed 2, ", older.Out, StringComparison.Ordinal);
        Assert.DoesNotContain("999", older.Out, StringComparison.Ordinal);
    }

    [Fact]
    public void ALineBreakInANameThatIsNotQuotedCannotForgeARunAndStopsTheCommand()
    {
        const string Broken = "{\"workflow_runs\":[{\"created_at\":\"2026-12-01T00:00:00Z\",\"id\":102,"
            + "\"status\":\"completed\",\"workflow_id\":10,\"name\":\"CI\n"
            + "\"},{\"created_at\":\"2026-01-01T00:00:00Z\",\"id\":999,\"status\":\"completed\",\"workflow_id\":10,"
            + "\"name\":\"CI\"}]}";

        var result = Execute(new StubRuns(Broken), dryRun: false, "KEEP=0", "WINDOW_DAYS=1", "GITHUB_RUN_ID=1");

        Assert.NotEqual(0, result.Exit);
        Assert.Contains("nothing is deleted", result.Err, StringComparison.Ordinal);
        Assert.DoesNotContain("999", result.Out, StringComparison.Ordinal);
        Assert.True(result.Calls.SequenceEqual([StubRuns.ListCall]), Unexpected);
    }

    [Theory]
    [InlineData("KEEP", "abc")]
    [InlineData("KEEP", "-1")]
    [InlineData("KEEP", "1.5")]
    [InlineData("KEEP", "99999999999999999999")]
    [InlineData("WINDOW_DAYS", "x")]
    [InlineData("WINDOW_DAYS", "-3")]
    [InlineData("NOW_UTC", "yesterday")]
    [InlineData("NOW_UTC", "2026-12-22 12:00:00")]
    [InlineData("NOW_UTC", "2026-02-30T00:00:00Z")]
    [InlineData("NOW_UTC", "2026-12-22T24:00:00Z")]
    public void AParameterThatIsNotValidStopsTheCommandBeforeAnyCall(string name, string value)
    {
        var result = Run(Scenario, dryRun: false, $"{name}={value}");

        Assert.NotEqual(0, result.Exit);
        Assert.Contains(name, result.Err, StringComparison.Ordinal);
        Assert.True(result.Calls.Count == 0, Unexpected);
    }

    private static string Stamp(DateTime instant) =>
        instant.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    private static string[] Out(Result result) => result.Out.Split('\n');

    private static string[] Ids(string text, string verb) =>
        [.. text.Split('\n')
            .Where(line => line.StartsWith(verb + " ", StringComparison.Ordinal))
            .Select(line => line.Split(' ')[verb.Count(c => c == ' ') + 1])
            .Order(StringComparer.Ordinal)];

    private static List<long> Deleted(Result result)
    {
        Assert.True(result.Calls.Count > 0, "the stub gh was never called");
        return [.. result.Calls.Where(call => call != StubRuns.ListCall)];
    }

    private static string Hot(string created, int id) => $"{created} {id} completed 90 Hot";

    private static Result Run(IEnumerable<string> runs, bool dryRun, params string[] overrides)
    {
        return Execute(new StubRuns(StubRuns.Page(runs)), dryRun, overrides);
    }

    private static Result Execute(StubRuns stub, bool dryRun, params string[] overrides)
    {
        var values = new Dictionary<string, string?>
        {
            ["GITHUB_REPOSITORY"] = "octo/linq",
            ["GITHUB_RUN_ID"] = "999",
            ["KEEP"] = "2",
            ["WINDOW_DAYS"] = "3",
            ["NOW_UTC"] = Now,
            ["DRY_RUN"] = dryRun ? "1" : null,
        };
        foreach (var entry in overrides)
        {
            var at = entry.IndexOf('=', StringComparison.Ordinal);
            values[entry[..at]] = entry[(at + 1)..];
        }

        using var output = new StringWriter { NewLine = "\n" };
        using var error = new StringWriter { NewLine = "\n" };
        var context = new ToolContext(output, name => values.GetValueOrDefault(name));
        var exit = Exit(new PruneRunsCommand(stub.Run, context), error);
        return new Result(exit, output.ToString(), error.ToString(), stub.Calls);
    }

    private static int Exit(PruneRunsCommand command, TextWriter error)
    {
        try
        {
            return command.Run([]);
        }
        catch (ToolFailure failure)
        {
            error.WriteLine(failure.Message);
            return 1;
        }
    }

    private sealed record Result(int Exit, string Out, string Err, List<long> Calls);
}
