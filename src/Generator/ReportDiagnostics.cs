using System.Collections.Immutable;
using System.Linq;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using CodeLocation = Microsoft.CodeAnalysis.Location;

namespace LinqLite.Generator;

internal static class ReportDiagnostics
{
    // The driver filters a generator diagnostic by the compilation options alone when it has no source tree, and no
    // report diagnostic has one, so an id that is suppressed here cannot reach any reader.
    public static bool Enabled(CompilationOptions options) =>
        IsOn(ReportDescriptors.Intercepted, options)
        || IsOn(ReportDescriptors.Refused, options)
        || IsOn(ReportDescriptors.Summary, options);

    public static Diagnostic ForChain(ChainReportEntry entry)
    {
        var properties = ImmutableDictionary.CreateBuilder<string, string?>();
        properties[ReportDescriptors.OutcomeProperty] = entry.Outcome.ToString();
        properties[ReportDescriptors.ChainProperty] = entry.Chain;
        if (entry.Reason is { } reason)
        {
            properties[ReportDescriptors.ReasonProperty] = reason.ToString();
            properties[ReportDescriptors.LinkProperty] = entry.Link;
        }

        var descriptor = entry.Outcome == ChainOutcome.Intercepted ? ReportDescriptors.Intercepted
            : ReportDescriptors.Refused;
        return Diagnostic.Create(descriptor, entry.Place.ToLocation(), null, properties.ToImmutable(), Message(entry));
    }

    public static Diagnostic ForSummary(ImmutableArray<ChainReportEntry> entries)
    {
        var intercepted = entries.Count(entry => entry.Outcome == ChainOutcome.Intercepted);
        var reasons = entries
            .Where(entry => entry.Reason is not null)
            .GroupBy(entry => entry.Reason!.Value)
            .OrderBy(group => group.Key.ToString(), System.StringComparer.Ordinal)
            .ToList();
        var properties = ImmutableDictionary.CreateBuilder<string, string?>();
        properties[ReportDescriptors.ChainsProperty] = entries.Length.ToString();
        properties[ReportDescriptors.InterceptedProperty] = intercepted.ToString();
        properties[ReportDescriptors.RefusedProperty] = (entries.Length - intercepted).ToString();
        foreach (var group in reasons)
        {
            properties[ReportDescriptors.ReasonCountPrefix + group.Key] = group.Count().ToString();
        }

        var detail = string.Join(", ", reasons.Select(group => group.Key + " " + group.Count()));
        var message = "Interception report: " + entries.Length + " chains, " + intercepted + " intercepted, "
            + (entries.Length - intercepted) + " refused" + (detail.Length == 0 ? string.Empty : " (" + detail + ")");
        return Diagnostic.Create(ReportDescriptors.Summary, CodeLocation.None, null, properties.ToImmutable(), message);
    }

    private static bool IsOn(DiagnosticDescriptor descriptor, CompilationOptions options) =>
        descriptor.GetEffectiveSeverity(options) != ReportDiagnostic.Suppress;

    private static string Message(ChainReportEntry entry) => entry.Reason is not { } reason
        ? "Intercepted " + entry.Chain
        : "Refused [" + reason + "] " + entry.Chain
            + (entry.Link.Length == 0 ? string.Empty : " at link " + entry.Link);
}
