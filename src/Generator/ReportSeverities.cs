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

    // For a diagnostic of the whole compilation: the strongest section wins, and it is off where every tree says off.
    public static ReportDiagnostic OfAll(IReadOnlyCollection<ReportDiagnostic> sections)
    {
        var on = sections.Where(Turns).ToList();
        if (on.Count > 0)
        {
            return on.Min();
        }

        return sections.All(section => section == ReportDiagnostic.Suppress)
            ? ReportDiagnostic.Suppress
            : ReportDiagnostic.Default;
    }

    public static ReportDiagnostic OfCompilation(Compilation compilation, string id,
        CancellationToken cancellationToken) =>
        OfAll(compilation.SyntaxTrees.Select(tree => InTree(compilation, tree, id, cancellationToken)).ToList());

    private static bool Turns(ReportDiagnostic severity) =>
        severity is not (ReportDiagnostic.Default or ReportDiagnostic.Suppress);
}
