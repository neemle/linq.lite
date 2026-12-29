using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// A report id an .editorconfig turned on is on by default at that severity, or its treeless report is dropped.
public static class ReportDescriptors
{
    public const string InterceptedId = "LQL0001";

    public const string RefusedId = "LQL0002";

    public const string SummaryId = "LQL0003";

    public const string TargetNotSupportedId = "LQL0004";

    public const string ChainTooLongId = "LQL0100";

    public const string ChainFailedId = "LQL0102";

    public const string SignedQueryId = "LQL0103";

    public const string OutcomeProperty = "Outcome";

    public const string TargetProperty = "Target";

    public const string ReasonProperty = "Reason";

    public const string LinkProperty = "Link";

    public const string ChainProperty = "Chain";

    public const string ChainsProperty = "Chains";

    public const string InterceptedProperty = "Intercepted";

    public const string RefusedProperty = "Refused";

    public const string ReasonCountPrefix = "Reason.";

    private const string Category = "LinqLite.Report";

    public static DiagnosticDescriptor Intercepted { get; } = Create(InterceptedId, "Chain intercepted");

    public static DiagnosticDescriptor Refused { get; } = Create(RefusedId, "Chain refused");

    public static DiagnosticDescriptor Summary { get; } = Create(SummaryId, "Interception report summary");

    public static DiagnosticDescriptor TargetNotSupported { get; } =
        Create(TargetNotSupportedId, "Target framework not supported");

    public static DiagnosticDescriptor ChainTooLong { get; } = new(
        ChainTooLongId,
        "Chain too long",
        "This chain makes {0} calls before its last call, over the limit of {1} for a chain with a Select that names "
            + "more than {1} distinct types or a type the generated code cannot write, so it stays on System.Linq",
        "LinqLite",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static DiagnosticDescriptor ChainFailed { get; } = new(
        ChainFailedId,
        "Chain not generated",
        "LinqLite failed on the chain at {0} with {1}, so it stays on System.Linq",
        "LinqLite",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static DiagnosticDescriptor SignedQuery(bool strict) => new(
        SignedQueryId,
        "Queries of a signed assembly stay on System.Linq",
        "{0}",
        "LinqLite",
        strict ? DiagnosticSeverity.Error : DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static DiagnosticDescriptor At(DiagnosticDescriptor report, ReportDiagnostic severity) =>
        severity == ReportDiagnostic.Default
            ? report
            : new(report.Id, report.Title, "{0}", Category, Level(severity), isEnabledByDefault: true);

    private static DiagnosticSeverity Level(ReportDiagnostic severity) => severity switch
    {
        ReportDiagnostic.Error => DiagnosticSeverity.Error,
        ReportDiagnostic.Warn => DiagnosticSeverity.Warning,
        ReportDiagnostic.Hidden => DiagnosticSeverity.Hidden,
        _ => DiagnosticSeverity.Info,
    };

    private static DiagnosticDescriptor Create(string id, string title) =>
        new(id, title, "{0}", Category, DiagnosticSeverity.Info, isEnabledByDefault: false);
}
