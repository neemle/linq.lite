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

    [Theory]
    [InlineData("true", "false", false)]
    [InlineData("false", "false", true)]
    [InlineData("false", "false", false)]
    [InlineData("true", "true", true)]
    public void NoEntryIsBuiltWhenNothingCanBeReported(string enabled, string embedded, bool reportIdsOn)
    {
        var run = Harness.TrackReport([Calls], Properties(enabled, embedded),
            reportIdsOn ? On(ReportDescriptors.InterceptedId) : Off)[0];

        Assert.Empty(Entries(run));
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

        Assert.Single(Entries(run).OfType<ChainReportEntry>());
    }

    [Fact]
    public void TurningAReportIdOnAndOffInOneDriverTurnsTheReportOnAndOff()
    {
        var runs = Harness.TrackReport([Calls], Properties("true", "false"), Off,
            On(ReportDescriptors.InterceptedId), Off);

        Assert.Equal([0, 1, 0], runs.Select(run => run.Diagnostics.Length));
    }

    private static IEnumerable<object?> Entries(GeneratorRunResult run) =>
        run.TrackedSteps.TryGetValue(ReportTrackingNames.Entries, out var steps)
            ? steps.SelectMany(step => step.Outputs).Select(output => output.Value)
            : [];

    private static Dictionary<string, string> Properties(string enabled, string embedded) =>
        new() { ["LinqLiteEnabled"] = enabled, ["LinqLiteEmbedded"] = embedded };

    private static CSharpCompilationOptions On(string id) =>
        Off.WithSpecificDiagnosticOptions(new Dictionary<string, ReportDiagnostic> { [id] = ReportDiagnostic.Info });
}
