// What an .editorconfig section says of a report id; the compiler cannot apply it to a diagnostic without a tree.
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

internal static class ReportSeverities
{
    private static readonly string[] Ids =
        [ReportDescriptors.InterceptedId, ReportDescriptors.RefusedId, ReportDescriptors.SummaryId];

    public static bool Enabled(Compilation compilation, CancellationToken cancellationToken) =>
        ReportDiagnostics.Enabled(compilation.Options)
        || compilation.SyntaxTrees.Any(tree =>
            Ids.Any(id => Turns(InTree(compilation, tree, id, cancellationToken))));

    // Default when no section of the tree names the id: the compilation options then decide alone.
    public static ReportDiagnostic InTree(Compilation compilation, SyntaxTree tree, string id,
        CancellationToken cancellationToken) =>
        compilation.Options.SyntaxTreeOptionsProvider is { } provider
        && provider.TryGetDiagnosticValue(tree, id, cancellationToken, out var severity)
            ? severity
            : ReportDiagnostic.Default;

    // The summary is of the whole compilation: the strongest section wins, and it is off where every tree says off.
    public static ReportDiagnostic OfSummary(IReadOnlyCollection<ChainReportEntry> entries)
    {
        var on = entries.Select(entry => entry.SummarySeverity).Where(Turns).ToList();
        if (on.Count > 0)
        {
            return on.Min();
        }

        return entries.All(entry => entry.SummarySeverity == ReportDiagnostic.Suppress)
            ? ReportDiagnostic.Suppress
            : ReportDiagnostic.Default;
    }

    private static bool Turns(ReportDiagnostic severity) =>
        severity is not (ReportDiagnostic.Default or ReportDiagnostic.Suppress);
}
