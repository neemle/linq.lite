// An .editorconfig section turns a report id on and off per tree, though the diagnostic itself has no tree.
using System.Collections.Immutable;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReportEditorConfigTests
{
    private const string Chains =
        "using System;\nusing System.Linq;\n\nConsole.WriteLine(new[] { 1, 2, 3 }.Where(x => x > 1).Count());\n"
            + "Console.WriteLine(new[] { 1, 2, 3 }.Where(x => x > 1).Reverse().Where(x => x > 1).Count());\n";

    private static readonly string[] All =
        [ReportDescriptors.InterceptedId, ReportDescriptors.RefusedId, ReportDescriptors.SummaryId];

    private static readonly CSharpCompilationOptions Off = new(OutputKind.ConsoleApplication);

    [Theory]
    [InlineData(ReportDescriptors.InterceptedId)]
    [InlineData(ReportDescriptors.RefusedId)]
    [InlineData(ReportDescriptors.SummaryId)]
    public void ASectionTurnsOnItsIdAndNoOther(string id)
    {
        var reported = Reported(Section([id], ReportDiagnostic.Info));

        var one = Assert.Single(reported);
        Assert.Equal(id, one.Id);
        Assert.Equal(DiagnosticSeverity.Info, one.Severity);
    }

    [Theory]
    [InlineData(ReportDiagnostic.Warn, DiagnosticSeverity.Warning)]
    [InlineData(ReportDiagnostic.Hidden, DiagnosticSeverity.Hidden)]
    public void TheSeverityOfTheSectionIsTheSeverityReported(ReportDiagnostic section, DiagnosticSeverity expected)
    {
        var reported = Reported(Section(All, section));

        Assert.Equal(All.Order(StringComparer.Ordinal), reported.Select(one => one.Id).Order(StringComparer.Ordinal));
        Assert.All(reported, one => Assert.Equal(expected, one.Severity));
    }

    [Fact]
    public void ASectionThatSaysNoneSilencesWhatTheGlobalOptionsTurnOn()
    {
        var on = Section(All, ReportDiagnostic.Suppress)
            .WithSpecificDiagnosticOptions(All.ToDictionary(id => id, _ => ReportDiagnostic.Info));

        Assert.Empty(Reported(on));
    }

    [Fact]
    public void ACompilationWideNoWarnStillSilencesASection()
    {
        var silenced = Section(All, ReportDiagnostic.Info)
            .WithSpecificDiagnosticOptions(All.ToDictionary(id => id, _ => ReportDiagnostic.Suppress));

        Assert.Empty(Reported(silenced));
    }

    [Fact]
    public void ASectionTurnsOnTheWarningOfAnUnsupportedTarget()
    {
        var properties = new Dictionary<string, string>
        {
            ["LinqLiteEnabled"] = "true",
            ["LinqLiteEmbedded"] = "false",
            ["TargetFrameworkIdentifier"] = ".NETCoreApp",
            ["TargetFrameworkVersion"] = "v9.0",
        };

        var options = Section([ReportDescriptors.TargetNotSupportedId], ReportDiagnostic.Info);

        var run = Harness.TrackReport([Chains], properties, options)[0];

        Assert.Null(run.Exception);
        Assert.Equal(ReportDescriptors.TargetNotSupportedId,
            Assert.Single(Effective(run.Diagnostics, options)).Id);
    }

    [Fact]
    public void AnEditorConfigSectionEnablesTheReportInAConsumerBuild()
    {
        const string program = """
            using System;
            using System.Linq;

            Console.WriteLine(new[] { 1, 2, 3 }.Where(x => x > 1).Count());
            """;
        var config = "root = true\n[*.cs]\n"
            + string.Concat(All.Select(id => "dotnet_diagnostic." + id + ".severity = suggestion\n"));

        var result = ConsumerBuild.RunWith(program, ".editorconfig", config, "-p:ReportOn=false");

        Assert.True(result.ExitCode == 0, result.BuildLog);
        Assert.Contains("\"ruleId\": \"LQL0001\"", result.ErrorLog, StringComparison.Ordinal);
        Assert.Contains("\"ruleId\": \"LQL0003\"", result.ErrorLog, StringComparison.Ordinal);
    }

    [Fact]
    public void OneIdRaisedToAnErrorIsReportedAsAnErrorAndNoOther()
    {
        var raised = Off.WithSpecificDiagnosticOptions(
            ImmutableDictionary<string, ReportDiagnostic>.Empty.Add(
                ReportDescriptors.InterceptedId, ReportDiagnostic.Error));

        var reported = Reported(raised);

        Assert.All(reported, one => Assert.Equal(ReportDescriptors.InterceptedId, one.Id));
        Assert.Equal(DiagnosticSeverity.Error, Assert.Single(reported).Severity);
    }

    [Fact]
    public void WarnAsErrorOnOneIdFailsAConsumerBuildWithThatIdAlone()
    {
        const string program = """
            using System;
            using System.Linq;

            Console.WriteLine(new[] { 1, 2, 3 }.Where(x => x > 1).Count());
            """;

        var result = ConsumerBuild.Run(program,
            "-p:ReportOn=false", "-p:WarningsAsErrors=" + ReportDescriptors.InterceptedId);

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains("error " + ReportDescriptors.InterceptedId, result.BuildLog, StringComparison.Ordinal);
        Assert.DoesNotContain("error CS", result.BuildLog, StringComparison.Ordinal);
    }

    private static CSharpCompilationOptions Section(IReadOnlyCollection<string> ids, ReportDiagnostic severity) =>
        Off.WithSyntaxTreeOptionsProvider(new Sections(ids, severity));

    private static Diagnostic[] Reported(CSharpCompilationOptions options)
    {
        var run = Harness.TrackReport([Chains],
            new Dictionary<string, string> { ["LinqLiteEnabled"] = "true", ["LinqLiteEmbedded"] = "false" },
            options)[0];
        Assert.Null(run.Exception);
        return [.. Effective(run.Diagnostics, options).Where(one => All.Contains(one.Id))];
    }

    // What a build shows: a diagnostic of a descriptor that is off by default and named by no option is dropped.
    private static IEnumerable<Diagnostic> Effective(
        IEnumerable<Diagnostic> reported,
        CSharpCompilationOptions options) =>
        CompilationWithAnalyzers.GetEffectiveDiagnostics(
            reported, CSharpCompilation.Create("Effective", options: options));

    // What the compiler makes of a [*.cs] section: a severity for the id in every tree, and none globally.
    private sealed class Sections(IReadOnlyCollection<string> ids, ReportDiagnostic severity)
        : SyntaxTreeOptionsProvider
    {
        public override GeneratedKind IsGenerated(SyntaxTree tree, CancellationToken cancellationToken) =>
            GeneratedKind.Unknown;

        public override bool TryGetDiagnosticValue(SyntaxTree tree, string diagnosticId,
            CancellationToken cancellationToken, out ReportDiagnostic value)
        {
            value = severity;
            return ids.Contains(diagnosticId);
        }

        public override bool TryGetGlobalDiagnosticValue(string diagnosticId,
            CancellationToken cancellationToken, out ReportDiagnostic value)
        {
            value = ReportDiagnostic.Default;
            return false;
        }
    }
}
