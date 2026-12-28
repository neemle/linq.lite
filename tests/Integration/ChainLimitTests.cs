using System.Globalization;
using System.Text.RegularExpressions;
using LinqLite.Emit;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ChainLimitTests
{
    private const string Usings = "using System;\nusing System.Linq;\n";

    private const string Silenced = "-p:NoWarn=" + ReportDescriptors.ChainTooLongId;

    private const string NoSeverity = "dotnet_diagnostic." + ReportDescriptors.ChainTooLongId + ".severity = none\n";

    [Theory]
    [InlineData("-p:ReportOn=true")]
    [InlineData("-p:ReportOn=false")]
    public void WithWarningsAsErrorsTheBuildFailsOnTheLimitWarningOfLongerGenericChainsAndOnNothingElse(string report)
    {
        var program = ChainLimitPrograms.Matrix();

        var build = ConsumerBuild.Run(program, report);

        Assert.NotEqual(0, build.ExitCode);
        Assert.Equal([ReportDescriptors.ChainTooLongId], Codes(build.BuildLog));
        Assert.Equal(OverLines(program), WarningLines(build.ErrorLog));
    }

    [Fact]
    public void SilencedTheBuildBehavesAsWithTheGeneratorOffAndListsEveryChainOnce()
    {
        var program = ChainLimitPrograms.Matrix();

        var on = ConsumerBuild.Run(program, Silenced);
        var off = ConsumerBuild.Run(program, "-p:LinqLiteEnabled=false");

        Assert.True(on.ExitCode == 0, on.BuildLog + on.Output);
        Assert.True(off.ExitCode == 0, off.BuildLog + off.Output);
        Assert.Equal(off.Output, on.Output);
        Assert.NotEmpty(on.GeneratedFiles);
        Assert.Empty(off.GeneratedFiles);
        Assert.Empty(WarningLines(off.ErrorLog));
        AssertListed(program, BuildDiagnostic.Read(on.ErrorLog));
    }

    [Theory]
    [InlineData("#pragma warning disable " + ReportDescriptors.ChainTooLongId, "", "", "")]
    [InlineData("", "report.globalconfig", "\n" + NoSeverity, "")]
    [InlineData("", ".editorconfig", "root = true\n[*.cs]\n" + NoSeverity, "")]
    [InlineData("", "", "", "-p:WarningsNotAsErrors=" + ReportDescriptors.ChainTooLongId)]
    public void EveryStatedWayOfSilencingTheWarningBuilds(string line, string file, string text, string property)
    {
        var build = ConsumerBuild.RunWith(ChainLimitPrograms.Single(line), file, text,
            property.Length == 0 ? [] : [property]);

        Assert.True(build.ExitCode == 0, build.BuildLog);
        Assert.Equal(property.Length == 0 ? [] : [ReportDescriptors.ChainTooLongId], Codes(build.BuildLog));
    }

    [Fact]
    public void TheWarningNamesTheCallsAndTheLimitAndSaysWhereTheChainStays()
    {
        var run = Harness.Report(Usings + ChainLimitPrograms.Single(string.Empty, "D"));

        var warning = Assert.Single(run.Report, d => d.Id == ReportDescriptors.ChainTooLongId);
        Assert.Equal(Microsoft.CodeAnalysis.DiagnosticSeverity.Warning, warning.Severity);
        Assert.Equal(
            "This chain makes " + (ChainLimit.CallsBeforeTheLast + 1) + " calls before its last call, over the limit "
                + "of " + ChainLimit.CallsBeforeTheLast + " for a chain with a Select that names more than "
                + ChainLimit.CallsBeforeTheLast + " distinct types or a type the generated code cannot write, "
                + "so it stays on System.Linq",
            warning.GetMessage(CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("new[] { 1 }.AsQueryable()", ".Where(x => x > 0)")]
    [InlineData("new Own { 1 }", ".Where(1)")]
    public void ALongChainOfCallsThatAreNotSystemLinqEnumerablesBuildsWithoutTheWarning(string root, string link)
    {
        var program = "Console.WriteLine(" + root
            + string.Concat(Enumerable.Repeat(link, ChainLimit.CallsBeforeTheLast + 1)) + ".ToList().Count);\n"
            + "sealed class Own : List<int> { public Own Where(int least) => this; }\n";

        var build = ConsumerBuild.Run(program);

        Assert.True(build.ExitCode == 0, build.BuildLog);
        Assert.Empty(Codes(build.BuildLog));
        Assert.Empty(WarningLines(build.ErrorLog));
    }

    [Theory]
    [InlineData("new[] { 1 }.AsQueryable()", "")]
    [InlineData("new Own { 1 }", ".Where(1)")]
    public void ALongSelectChainWithACallThatIsNotSystemLinqEnumerableBuildsWithoutTheWarning(string root, string own)
    {
        var program = "Console.WriteLine(" + root + own + ".Select(x => new { x })"
            + string.Concat(Enumerable.Repeat(".Where(y => y.x > 0)", ChainLimit.CallsBeforeTheLast))
            + ".ToList().Count);\n"
            + "sealed class Own : List<int> { public Own Where(int least) => this; }\n";

        var build = ConsumerBuild.Run(program);

        Assert.True(build.ExitCode == 0, build.BuildLog);
        Assert.Empty(Codes(build.BuildLog));
        Assert.Empty(WarningLines(build.ErrorLog));
    }

    [Fact]
    public void ALongSelectChainOverARootThatCannotBeInterceptedSaysSoAndDoesNotWarn()
    {
        var twin = Usings + "file static class Init\n{\n    internal static int Run() => Enumerable.Range(0, 3)"
            + ".Select(x => new { x })"
            + string.Concat(Enumerable.Repeat(".Where(y => y.x > 0)", ChainLimit.CallsBeforeTheLast))
            + ".ToList().Count;\n}\n";

        var run = Harness.Report(["System.Console.WriteLine();\n", twin, twin], null);

        Assert.DoesNotContain(run.Report, d => d.Id == ReportDescriptors.ChainTooLongId);
        var chains = ReportReader.Chains(run.Report);
        Assert.Equal(2, chains.Length);
        Assert.All(chains, chain => Assert.Equal(("LocationNotInterceptable", "Range"), (chain.Reason, chain.Link)));
    }

    [Theory]
    [InlineData("false", "false")]
    [InlineData("true", "true")]
    public void AStoodDownGeneratorDoesNotWarn(string enabled, string embedded)
    {
        var run = Harness.Report(Usings + ChainLimitPrograms.Single(string.Empty, "D"),
            new Dictionary<string, string> { ["LinqLiteEnabled"] = enabled, ["LinqLiteEmbedded"] = embedded });

        Assert.Empty(run.Report.Where(d => d.Id == ReportDescriptors.ChainTooLongId));
    }

    private static IEnumerable<string> Codes(string buildLog) => Regex
        .Matches(buildLog, @"\b(?:error|warning) ([A-Z]+[0-9]+):").Select(match => match.Groups[1].Value)
        .Distinct();

    private static IEnumerable<int> WarningLines(string errorLog) => BuildDiagnostic.Read(errorLog)
        .Where(d => d.Id == ReportDescriptors.ChainTooLongId).Select(d => d.Line).Order();

    private static IEnumerable<int> OverLines(string program) => Enumerable.Range(0, ChainLimitPrograms.Sites.Count)
        .Where(site => ChainLimitPrograms.Sites[site].IsOver)
        .Select(site => ChainLimitPrograms.LineOf(program, site))
        .Order();

    private static void AssertListed(string program, IReadOnlyList<BuildDiagnostic> log)
    {
        for (var site = 0; site < ChainLimitPrograms.Sites.Count; site++)
        {
            AssertEntry(log, ChainLimitPrograms.LineOf(program, site), Expected(ChainLimitPrograms.Sites[site]));
        }

        Assert.All(
            ChainLimitPrograms.LinesMarked(program, ChainLimitPrograms.Within), line => AssertEntry(log, line, null));
        // A consumer build patches query calls, so a query is a root like any other and its select is a link of it.
        var query = AssertEntry(log, ChainLimitPrograms.LinesMarked(program, ChainLimitPrograms.Query).Single(), null);
        Assert.StartsWith("Intercepted Select.Where.", query.Message, StringComparison.Ordinal);
        Assert.All(ChainLimitPrograms.LinesMarked(program, ChainLimitPrograms.Foreign),
            line => AssertEntry(log, line, RefusalReason.LinkOutsideUnitTable));
        Assert.All(ChainLimitPrograms.LinesMarked(program, ChainLimitPrograms.ForeignRoot),
            line => AssertEntry(log, line, RefusalReason.RootTypeNotSupported));
        Assert.DoesNotContain(log, d => ChainLimitPrograms.LinesMarked(program, ChainLimitPrograms.Unlisted)
            .Contains(d.Line) && d.Id.StartsWith("LQL", StringComparison.Ordinal));
    }

    private static RefusalReason? Expected(ChainLimitSite site) => site switch
    {
        { IsOver: true } => RefusalReason.ChainTooLong,
        { Shape.End: ChainLimitEnd.NoTerminal } => RefusalReason.NoTerminal,
        { Shape.End: ChainLimitEnd.OutsideTable } => RefusalReason.LinkOutsideUnitTable,
        _ => null,
    };

    private static BuildDiagnostic AssertEntry(IReadOnlyList<BuildDiagnostic> log, int line, RefusalReason? reason)
    {
        var entry = Assert.Single(log, d => d.Line == line
            && d.Id is ReportDescriptors.InterceptedId or ReportDescriptors.RefusedId);

        Assert.StartsWith(reason is null ? "Intercepted " : "Refused [" + reason + "] ", entry.Message,
            StringComparison.Ordinal);
        return entry;
    }
}
