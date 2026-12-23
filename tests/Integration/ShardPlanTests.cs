using System.Xml.Linq;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ShardPlanTests : IDisposable
{
    private readonly DirectoryInfo work = Directory.CreateTempSubdirectory("shard-plan-");

    [Theory]
    [InlineData("Ns.Class.Method", "Ns.Class")]
    [InlineData("Ns.Class.Method(text: \"a.b\", n: 1.5)", "Ns.Class")]
    [InlineData("Method", "Method")]
    [InlineData("Ns.Class.Method()", "Ns.Class")]
    public void TheClassOfACaseIsTheNameBeforeItsLastDotInFrontOfTheFirstParenthesis(string name, string expected)
    {
        Assert.Equal(expected, new TrxCase(name, TimeSpan.Zero).Class);
    }

    [Theory]
    [InlineData("plain", "plain")]
    [InlineData("a \\\"quoted\\\" word", "a \"quoted\" word")]
    [InlineData("back\\\\slash", "back\\slash")]
    [InlineData("\\\\\\\"", "\\\"")]
    [InlineData("a lone \\ and a trailing \\", "a lone \\ and a trailing \\")]
    public void TheEscapingOfTheRunnerForTheBackslashAndTheDoubleQuoteIsUndone(string escaped, string expected)
    {
        Assert.Equal(expected, NameEscape.Decode(escaped));
    }

    [Fact]
    public void AReadTrxHoldsTheDecodedNamesTheDurationsAndTheWallTimeOfTheRun()
    {
        (string, double)[] cases = [("N.C.M(t: \\\"x\\\")", 12.5), ("N.C.K", 1)];
        var path = TrxFixture.Write(work.FullName, "a.trx", TimeSpan.FromSeconds(30), cases);

        var run = TrxReader.Read(path);

        Assert.Equal(TimeSpan.FromSeconds(30), run.Wall);
        Assert.Equal(["N.C.M(t: \"x\")", "N.C.K"], run.Cases.Select(c => c.Name));
        Assert.Equal([12.5, 1], run.Cases.Select(c => c.Duration.TotalSeconds));
    }

    [Fact]
    public void TheNamesOfARealRunAreTheNamesOfTheListingOfTheSameExecutable()
    {
        var prefix = typeof(Fnv1a64Tests).FullName + ".";
        var cases = OwnListing.Cases.Where(c => c.DisplayName.StartsWith(prefix, StringComparison.Ordinal)).ToList();
        var ids = cases.Select(c => c.Id).ToList();
        ShardRun.Execute(new ShardRunPlan(OwnListing.Executable(), work.FullName, "Real-0", ids, 1000));

        var run = TrxReader.Read(Path.Join(work.FullName, "result-Real-0-0.trx"));

        var expected = cases.Select(c => c.DisplayName).Order(StringComparer.Ordinal);
        Assert.Equal(expected, run.Cases.Select(c => c.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void TheNamesOfARealRunThatHoldQuotesAndBackslashesAreTheNamesOfTheListing()
    {
        var prefix = typeof(TestListingTests).FullName + ".";
        var cases = OwnListing.Cases.Where(c => c.DisplayName.StartsWith(prefix, StringComparison.Ordinal)).ToList();
        Assert.Contains(cases, c => c.DisplayName.Contains("\\\"", StringComparison.Ordinal));
        var ids = cases.Select(c => c.Id).ToList();
        var budget = ShardRun.DefaultBudget;
        ShardRun.Execute(new ShardRunPlan(OwnListing.Executable(), work.FullName, "Real-1", ids, budget));

        var run = TrxReader.Read(Path.Join(work.FullName, "result-Real-1-0.trx"));

        var expected = cases.Select(c => c.DisplayName).Order(StringComparer.Ordinal);
        Assert.Equal(expected, run.Cases.Select(c => c.Name).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("executor://run/xunit.v3/3.2.2", "N.C.M(t: \"x\")")]
    [InlineData("executor://run/xunit.v3/4.0.4", "N.C.M(t: \\\"x\\\")")]
    public void TheNamesAreDecodedOnlyForAFileThatARunnerBeforeFourWrote(string adapter, string expected)
    {
        var path = TrxFixture.Write(work.FullName, "a.trx", TimeSpan.FromSeconds(30), [("N.C.M(t: \\\"x\\\")", 1)]);
        var document = XDocument.Load(path);
        document.Root!.Add(new XElement("TestMethod", new XAttribute("adapterTypeName", adapter)));
        document.Save(path);

        Assert.Equal([expected], TrxReader.Read(path).Cases.Select(c => c.Name));
    }

    [Fact]
    public void TheRatioIsTheSumOfTheCaseDurationsOverTheSumOfTheRunWallTimes()
    {
        var one = new TrxRun([new TrxCase("A.B.c", TimeSpan.FromSeconds(60))], TimeSpan.FromSeconds(20));
        var two = new TrxRun([new TrxCase("A.B.d", TimeSpan.FromSeconds(60))], TimeSpan.FromSeconds(40));

        Assert.Equal(2.0, ShardPlanner.Ratio([one, two]), 6);
    }

    [Fact]
    public void RunsWithoutAnyDurationOrWallTimeCannotGiveARatio()
    {
        var timed = new TrxCase("A.b", TimeSpan.FromSeconds(1));

        Assert.Throws<ToolFailure>(() => ShardPlanner.Ratio([new TrxRun([], TimeSpan.FromSeconds(1))]));
        Assert.Throws<ToolFailure>(() => ShardPlanner.Ratio([new TrxRun([timed], TimeSpan.Zero)]));
    }

    [Fact]
    public void OneShardPredictsTheLongerOfItsLongestClassAndItsSumOverTheRatio()
    {
        var heavy = new TrxCase("N.Heavy.one", TimeSpan.FromMinutes(10));
        var light = Enumerable.Range(0, 20).Select(i => new TrxCase($"N.Light{i}.m", TimeSpan.FromMinutes(1))).ToList();

        var split = ShardPlanner.Plan([heavy, .. light], 10, 1).Single();
        var parallel = ShardPlanner.Plan([heavy, .. light], 2, 1).Single();

        Assert.Equal(TimeSpan.FromMinutes(30), split.Sum);
        Assert.Equal(TimeSpan.FromMinutes(10), split.Chain);
        Assert.Equal("N.Heavy", split.ChainClass);
        Assert.Equal(TimeSpan.FromMinutes(10), split.Predicted);
        Assert.Equal(TimeSpan.FromMinutes(15), parallel.Predicted);
    }

    [Fact]
    public void TheCasesOfTheClassOfAShardAreChainedWhileDifferentClassesRunSideBySide()
    {
        var cases = new[]
        {
            new TrxCase("N.A.x", TimeSpan.FromMinutes(3)),
            new TrxCase("N.A.y", TimeSpan.FromMinutes(4)),
        };

        var shard = ShardPlanner.Plan(cases, 100, 1).Single();

        Assert.Equal(TimeSpan.FromMinutes(7), shard.Chain);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    public void EveryCaseLandsInExactlyOneShardOfTheCountByTheRuleOfTheTestShardCommand(int count)
    {
        var named = OwnListing.Cases.Take(500).Select(c => c.DisplayName);
        var cases = named.Select(name => new TrxCase(name, TimeSpan.FromSeconds(2))).ToList();

        var shards = ShardPlanner.Plan(cases, 1, count);

        Assert.Equal(count, shards.Count);
        Assert.Equal(cases.Count, shards.Sum(s => s.Cases));
        Assert.Equal(cases.Count * 2.0, shards.Sum(s => s.Sum.TotalSeconds), 6);
        for (var index = 0; index < count; index++)
        {
            Assert.Equal(cases.Count(c => new ShardSpec(index, count).Owns(c.Name)), shards[index].Cases);
        }
    }

    [Fact]
    public void TheCommandPrintsTheHeadAndOneTableForEveryCountUpToTheMaximumFromEveryTrxUnderTheDirectory()
    {
        var inner = Directory.CreateDirectory(Path.Join(work.FullName, "inner")).FullName;
        TrxFixture.Write(work.FullName, "a.trx", TimeSpan.FromSeconds(60), [("N.C.one", 30), ("N.D.two", 30)]);
        TrxFixture.Write(inner, "b.trx", TimeSpan.FromSeconds(60), [("N.E.three", 60)]);
        using var output = new StringWriter();

        var code = new ShardPlanCommand(new ToolContext(output, _ => null)).Run([work.FullName, "3"]);

        var text = output.ToString();
        Assert.Equal(0, code);
        GateAssert.Names(text, "2 TRX files, 3 test cases");
        GateAssert.Names(text, "ratio 1.00");
        foreach (var count in new[] { 1, 2, 3 })
        {
            GateAssert.Names(text, $"count {count}\n");
        }

        GateAssert.NamesNot(text, "count 4");
        var lines = text.Split('\n');
        Assert.Equal(6, lines.Count(l => l.StartsWith("  shard ", StringComparison.Ordinal)));
        Assert.Equal(3, lines.Count(l => l.StartsWith("  slowest predicted shard ", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("one")]
    [InlineData("one two three")]
    public void TheCommandNeedsADirectoryAndAMaximumCount(string arguments)
    {
        using var output = new StringWriter();
        var command = new ShardPlanCommand(new ToolContext(output, _ => null));

        var parts = arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var failure = Assert.Throws<ToolFailure>(() => command.Run(parts));

        GateAssert.Names(failure.Message, "usage: shard-plan <trx dir> <max count>");
    }

    [Theory]
    [InlineData("0")]
    [InlineData("x")]
    [InlineData("-1")]
    public void AMaximumCountBelowOneOrNoNumberIsRefused(string maximum)
    {
        using var output = new StringWriter();
        var command = new ShardPlanCommand(new ToolContext(output, _ => null));

        var failure = Assert.Throws<ToolFailure>(() => command.Run([work.FullName, maximum]));

        GateAssert.Names(failure.Message, "is not a count of at least 1");
    }

    [Fact]
    public void ADirectoryThatDoesNotExistAndADirectoryWithoutTrxFilesAreBothRefused()
    {
        using var output = new StringWriter();
        var command = new ShardPlanCommand(new ToolContext(output, _ => null));

        Assert.Throws<ToolFailure>(() => command.Run([Path.Join(work.FullName, "none"), "2"]));
        Assert.Throws<ToolFailure>(() => command.Run([work.FullName, "2"]));
    }

    public void Dispose()
    {
        work.Delete(true);
    }
}
