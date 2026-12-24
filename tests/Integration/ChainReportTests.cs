using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ChainReportTests
{
    private const string P = "x => T.P(x)";

    private const string F = "x => T.F(x)";

    private const string Q = "x => T.Q(x)";

    private const string Fixture = """
        Console.WriteLine(a.Where(x => T.P(x)).Select(x => T.F(x)).Sum());
        Console.WriteLine(a.Where(x => T.P(x)).Count());
        Console.WriteLine(a.Select(x => T.F(x)).Count());
        Console.WriteLine(a.Where(x => T.P(x)).Where(x => T.Q(x)).Count());
        IEnumerable<int> e = a;
        Console.WriteLine(e.Where(x => T.P(x)).Count());
        Console.WriteLine(a.Where(x => T.P(x)).Distinct().Count());
        foreach (var v in a.Where(x => T.P(x)).Select(x => T.F(x))) Console.WriteLine(v);
        Console.WriteLine((from x in a where T.P(x) select T.F(x)).Count());
        """;

    public static TheoryData<string, string, string, string> Reasons => new()
    {
        { "IEnumerable root", "IEnumerable<int> e = a; Console.WriteLine(e.Where(" + P + ").Count());",
            "RootTypeNotSupported", "" },
        { "no terminal", "foreach (var v in a.Where(" + P + ").Select(" + F + ")) Console.WriteLine(v);", "NoTerminal",
            "" },
        { "query syntax", "Console.WriteLine((from x in a where T.P(x) select T.F(x)).Count());", "QuerySyntax", "" },
        { "query syntax alone", "foreach (var v in from x in a select T.F(x)) Console.WriteLine(v);", "QuerySyntax",
            "" },
        { "query syntax in a chain", "Console.WriteLine((from x in a select T.F(x)).Where(" + Q + ").Count());",
            "QuerySyntax", "" },
        { "indexed Where", "Console.WriteLine(a.Where((x, i) => T.P(x) && i >= 0).Count());", "LinkOutsideUnitTable",
            "Where" },
        { "indexed Select", "Console.WriteLine(a.Select((x, i) => T.F(x) + i).Sum());", "LinkOutsideUnitTable",
            "Select" },
        { "Count on the root", "Console.WriteLine(a.Count());", "LinkOutsideUnitTable", "Count" },
        { "FirstOrDefault with a default value", "Console.WriteLine(a.Where(" + P + ").FirstOrDefault(-1));",
            "LinkOutsideUnitTable", "FirstOrDefault" },
        { "predicate Count on the root", "Console.WriteLine(a.Count(" + Q + "));", "LinkOutsideUnitTable", "Count" },
        { "Sum over long", "Console.WriteLine(a.Select(x => (long)T.F(x)).Sum());", "LinkOutsideUnitTable", "Sum" },
        { "static call form", "Console.WriteLine(Enumerable.Where(a, " + P + ").Count());", "RootTypeNotSupported",
            "" },
        { "conditional access", "int[]? n = a; Console.WriteLine(n?.Where(" + P + ").Count());",
            "ChainShapeNotSupported", "" },
        { "anonymous type", "Console.WriteLine(a.Select(x => new { V = x }).Count());", "TypeNotNameable", "" },
        { "tuple element", "(int, string)[] t = { (1, \"a\") }; Console.WriteLine(t.Where(e => e.Item1 > 0).Count());",
            "RootElementNotSupported", "" },
        { "Skip after a Where over a skip-take",
            "Console.WriteLine(a.Where(" + P + ").Skip(1).Where(" + P + ").Skip(1).Count());",
            "LinkOutsideUnitTable", "Skip" },
        { "Take after a Where over a skip-take",
            "Console.WriteLine(a.Where(" + P + ").Take(1).Where(" + P + ").Take(1).Count());",
            "LinkOutsideUnitTable", "Take" },
        { "Select after a skip-take", "Console.WriteLine(a.Where(" + P + ").Skip(1).Select(" + F + ").Sum());",
            "LinkOutsideUnitTable", "Select" },
        { "Take after a Where over a window over a Select",
            "Console.WriteLine(a.Select(" + F + ").Take(2).Where(" + P + ").Take(1).ToList().Count);",
            "LinkOutsideUnitTable", "Take" },
        { "Skip after a Where over a window",
            "Console.WriteLine(new List<int>(a).Take(2).Where(" + P + ").Skip(1).ToArray().Length);",
            "LinkOutsideUnitTable", "Skip" },
        { "Take over a range", "Console.WriteLine(a.Take(1..3).Count());", "LinkOutsideUnitTable", "Take" },
        { "terminal outside the table behind Skip", "Console.WriteLine(a.Skip(1).Average());",
            "LinkOutsideUnitTable", "Average" },
        { "indexed Where behind Skip", "Console.WriteLine(a.Skip(1).Where((x, i) => i >= 0).Count());",
            "LinkOutsideUnitTable", "Where" },
        { "Skip without terminal", "foreach (var v in a.Where(" + P + ").Skip(1)) Console.WriteLine(v);",
            "NoTerminal", "" },
        { "Skip over an IEnumerable root", "IEnumerable<int> e = a; Console.WriteLine(e.Skip(1).Count());",
            "RootTypeNotSupported", "" },
    };

    [Fact]
    public void TheNamedChainProgramsAreReportedAsInterceptedEachOnce()
    {
        foreach (var name in ChainPrograms.Names)
        {
            var run = Harness.Report(ChainPrograms.Source(name, 3));
            var chains = ReportReader.Chains(run.Report);

            var chain = Assert.Single(chains);
            Assert.Equal(ReportDescriptors.InterceptedId, chain.Id);
            Assert.Equal("Intercepted", chain.Outcome);
            Assert.Empty(chain.Reason);
            Assert.Equal(ChainPrograms.Links(name), chain.Chain.Split('.').Length);
        }
    }

    [Theory]
    [MemberData(nameof(Reasons))]
    public void ChainThatStaysOnSystemLinqIsReportedAsRefusedWithItsOwnReason(string name, string statement,
        string reason, string link)
    {
        Assert.NotEmpty(name);

        var run = Harness.Report(ChainPrograms.Wrap(ChainPrograms.Array(3), statement));
        var refused = Assert.Single(ReportReader.Chains(run.Report));

        Assert.Equal(ReportDescriptors.RefusedId, refused.Id);
        Assert.Equal("Refused", refused.Outcome);
        Assert.Equal(reason, refused.Reason);
        Assert.Equal(link, refused.Link);
        Assert.Empty(run.Result.GeneratedSources);
    }

    [Fact]
    public void ChainsOfOneUnitAreReportedOncePerChainInSourceOrder()
    {
        var run = Harness.Report(ChainPrograms.Wrap(ChainPrograms.Array(3), Fixture));
        var chains = ReportReader.Chains(run.Report);

        Assert.Equal(
            ["Intercepted", "Intercepted", "Intercepted", "Intercepted", "RootTypeNotSupported", "LinkOutsideUnitTable",
                "RootTypeNotSupported", "NoTerminal", "QuerySyntax"],
            chains.Select(chain => chain.Reason.Length == 0 ? chain.Outcome : chain.Reason));
        var statements = Fixture.Split('\n').Count(line => line.Contains("Console.WriteLine(")
            || line.Contains("foreach"));
        var splits = Fixture.Split("Distinct()").Length - 1;
        Assert.Equal(statements + splits, chains.Length);
        Assert.Equal(chains.Length, chains.Select(chain => (chain.Start, chain.Chain)).Distinct().Count());
    }

    [Fact]
    public void SummaryCarriesTheCountsOfInterceptedChainsAndOfRefusalsPerReason()
    {
        var run = Harness.Report(ChainPrograms.Wrap(ChainPrograms.Array(3), Fixture));
        var summary = ReportReader.Summary(run.Report);

        Assert.Equal("9", summary[ReportDescriptors.ChainsProperty]);
        Assert.Equal("4", summary[ReportDescriptors.InterceptedProperty]);
        Assert.Equal("5", summary[ReportDescriptors.RefusedProperty]);
        Assert.Equal("2", summary[ReportDescriptors.ReasonCountPrefix + "RootTypeNotSupported"]);
        foreach (var reason in new[] { "LinkOutsideUnitTable", "NoTerminal", "QuerySyntax" })
        {
            Assert.Equal("1", summary[ReportDescriptors.ReasonCountPrefix + reason]);
        }

        Assert.Equal(4, run.Report.Count(d => d.Id == ReportDescriptors.InterceptedId));
        Assert.Equal(5, run.Report.Count(d => d.Id == ReportDescriptors.RefusedId));
        Assert.Single(run.Report, d => d.Id == ReportDescriptors.SummaryId);
    }

    [Theory]
    [InlineData("a.Where(" + P + ").Distinct().Count()", "Where.Distinct", "Count")]
    [InlineData("a.Distinct().Where(" + P + ").Count()", "Distinct", "Where.Count")]
    public void ChainThatContainsAnotherLinqCallIsSplitThereAndEachPartIsItsOwnEntry(string expression,
        string distinctChain, string rootChain)
    {
        var run = Harness.Report(ChainPrograms.Wrap(ChainPrograms.Array(3), "Console.WriteLine(" + expression + ");"));
        var chains = ReportReader.Chains(run.Report);

        Assert.Equal(2, chains.Length);
        var distinct = Assert.Single(chains, chain => chain.Chain == distinctChain);
        Assert.Equal(("LinkOutsideUnitTable", "Distinct"), (distinct.Reason, distinct.Link));
        var count = Assert.Single(chains, chain => chain.Chain == rootChain);
        Assert.Equal(("RootTypeNotSupported", string.Empty), (count.Reason, count.Link));
    }

    [Fact]
    public void StoredChainIsReportedAsOneChainWithoutTerminalAndOneChainOverAnEnumerableRoot()
    {
        var run = Harness.Report(ChainPrograms.Wrap(ChainPrograms.Array(3),
            "var q = a.Where(" + P + "); Console.WriteLine(q.Count());"));

        Assert.Equal(["NoTerminal", "RootTypeNotSupported"],
            ReportReader.Chains(run.Report).Select(chain => chain.Reason));
    }

    [Fact]
    public void GenericCallSitesAreReportedAsInterceptedOrWithTheReasonOfTheNonGenericSite()
    {
        const string generics = """

            static class G
            {
                public static int Where<T>(T[] items, Func<T, bool> p) => items.Where(p).Count();

                public static int Select<T>(T[] items, Func<T, T> f) => items.Select(f).Select(f).Count();

                public static int Indexed<T>(T[] items, Func<T, int, bool> p) => items.Where(p).Count();
            }
            """;

        var statement = "Console.WriteLine(G.Where(a, " + P + ") + G.Select(a, x => x)"
            + " + G.Indexed(a, (x, i) => i > 0));";
        var run = Harness.Report(ChainPrograms.Wrap(ChainPrograms.Array(3), statement + generics));

        Assert.Equal(
            ["Intercepted", "Intercepted", "LinkOutsideUnitTable"],
            ReportReader.Chains(run.Report).Select(chain => chain.Reason.Length == 0 ? chain.Outcome : chain.Reason));
    }

    [Fact]
    public void ProgramWithNoChainHasNoReport()
    {
        var run = Harness.Report(ChainPrograms.Wrap(ChainPrograms.Array(3), "Console.WriteLine(a.Length);"));

        Assert.Empty(run.Report);
    }

    [Theory]
    [InlineData("LinqLiteEnabled", "false")]
    [InlineData("LinqLiteEmbedded", "true")]
    public void StoodDownGeneratorReportsNothing(string property, string value)
    {
        var properties = new Dictionary<string, string>
        {
            ["LinqLiteEnabled"] = "true",
            ["LinqLiteEmbedded"] = "false",
            [property] = value
        };

        var run = Harness.Report(ChainPrograms.Source("WhereCount", 3), properties);

        Assert.Empty(run.Report);
    }

    [Fact]
    public void ReportIsInformationalOnlyForEveryOutcome()
    {
        var run = Harness.Report(ChainPrograms.Wrap(ChainPrograms.Array(3), Fixture));

        Assert.NotEmpty(run.Report);
        Assert.All(run.Report, d => Assert.Equal(DiagnosticSeverity.Info, d.Severity));
        Assert.All(run.Report, d => Assert.False(d.Descriptor.IsEnabledByDefault));
        Assert.All(run.Report, d => Assert.False(d.IsWarningAsError));
        Assert.Empty(run.Result.Diagnostics);
    }

    [Fact]
    public void GeneratedSourcesAreByteIdenticalWithAndWithoutTheReport()
    {
        var source = ChainPrograms.Wrap(ChainPrograms.Array(3), Fixture);

        var without = Harness.Run(source);
        var with = Harness.Report(source).Result;

        Assert.NotEmpty(without.GeneratedSources);
        Assert.Equal(without.GeneratedNames, with.GeneratedNames);
        Assert.Equal(without.GeneratedSources, with.GeneratedSources);
        Assert.Equal(4, with.GeneratedSources.Length);
    }

    [Fact]
    public void ReportAddsNothingToTheCompiledProgram()
    {
        var source = ChainPrograms.Wrap(ChainPrograms.Array(3), Fixture);

        var classic = Harness.Classic(source);
        var reported = Harness.Report(source).Result;

        Parity.AssertSame(classic, reported);
        Assert.DoesNotContain(reported.GeneratedSources, text => text.Contains("LQL", StringComparison.Ordinal));
    }
}
