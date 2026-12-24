using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReportGateTests
{
    private const string Calls =
        "using System;\nusing System.Linq;\nusing System.Text;\n\nvar b = new StringBuilder();\n"
            + "b.Append(1.ToString()).Append(Math.Max(1, 2));\n"
            + "Console.WriteLine(new[] { 1, 2, 3 }.Where(x => x > 1).Count());\n";

    private static readonly CSharpCompilationOptions Off = new(OutputKind.ConsoleApplication);

    private static readonly string LongChain =
        "using System;\nusing System.Linq;\n\nRun(new[] { 1, 2, 3 });\n"
            + "static void Run<T>(T[] items) => Console.WriteLine(items"
            + string.Concat(Enumerable.Repeat(".Select(x => new[] { x })", ChainLimit.CallsBeforeTheLast + 1))
            + ".Count());\n";

    // A step that reaches no output is not tracked, so this shows the warning and not the absence of queries.
    [Theory]
    [InlineData("true", "false", 1)]
    [InlineData("false", "false", 0)]
    [InlineData("true", "true", 0)]
    public void OnlyAnActiveGeneratorWarnsAboutALongChain(string enabled, string embedded, int warnings)
    {
        var run = Harness.TrackReport([LongChain], Properties(enabled, embedded), Off)[0];

        Assert.Equal(warnings, run.Diagnostics.Count(d => d.Id == ReportDescriptors.ChainTooLongId));
        Assert.Null(run.Exception);
    }

    [Fact]
    public void ARunThatChangesNoTreeReportsNoLongChainAgain()
    {
        var run = Harness.TrackReport([LongChain], Properties("true", "false"), Off, Off)[1];

        Assert.Single(run.Diagnostics, d => d.Id == ReportDescriptors.ChainTooLongId);
        Assert.Single(Values(run, ReportTrackingNames.LongChains));
        var outputs = run.TrackedOutputSteps.SelectMany(steps => steps.Value).SelectMany(step => step.Outputs).ToList();
        Assert.NotEmpty(outputs);
        Assert.All(outputs, output => Assert.Equal(IncrementalStepRunReason.Cached, output.Reason));
    }

    [Theory]
    [InlineData("true", "false", false)]
    [InlineData("false", "false", true)]
    [InlineData("false", "false", false)]
    [InlineData("true", "true", true)]
    public void NoEntryIsBuiltWhenNothingCanBeReported(string enabled, string embedded, bool reportIdsOn)
    {
        var run = Harness.TrackReport([Calls], Properties(enabled, embedded),
            reportIdsOn ? On(ReportDescriptors.InterceptedId) : Off)[0];

        Assert.Empty(Values(run, ReportTrackingNames.Entries));
        Assert.Empty(run.Diagnostics);
        Assert.Null(run.Exception);
    }

    [Theory]
    [InlineData(ReportDescriptors.InterceptedId)]
    [InlineData(ReportDescriptors.RefusedId)]
    [InlineData(ReportDescriptors.SummaryId)]
    public void OneReportIdThatIsOnIsEnoughToBuildTheEntries(string id)
    {
        var run = Harness.TrackReport([Calls], Properties("true", "false"), On(id))[0];

        Assert.Single(Values(run, ReportTrackingNames.Entries).OfType<ChainReportEntry>());
    }

    [Fact]
    public void TurningAReportIdOnAndOffInOneDriverTurnsTheReportOnAndOff()
    {
        var runs = Harness.TrackReport([Calls], Properties("true", "false"), Off,
            On(ReportDescriptors.InterceptedId), Off);

        Assert.Equal([0, 1, 0], runs.Select(run => run.Diagnostics.Length));
    }

    private static IEnumerable<object?> Values(GeneratorRunResult run, string name) =>
        run.TrackedSteps.TryGetValue(name, out var steps)
            ? steps.SelectMany(step => step.Outputs).Select(output => output.Value)
            : [];

    private static Dictionary<string, string> Properties(string enabled, string embedded) =>
        new() { ["LinqLiteEnabled"] = enabled, ["LinqLiteEmbedded"] = embedded };

    private static CSharpCompilationOptions On(string id) =>
        Off.WithSpecificDiagnosticOptions(new Dictionary<string, ReportDiagnostic> { [id] = ReportDiagnostic.Info });
}
