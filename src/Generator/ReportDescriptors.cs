using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

public static class ReportDescriptors
{
    public const string InterceptedId = "LQL0001";

    public const string RefusedId = "LQL0002";

    public const string SummaryId = "LQL0003";

    public const string OutcomeProperty = "Outcome";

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

    private static DiagnosticDescriptor Create(string id, string title) =>
        new(id, title, "{0}", Category, DiagnosticSeverity.Info, isEnabledByDefault: false);
}
