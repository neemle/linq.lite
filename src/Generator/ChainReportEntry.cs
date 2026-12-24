using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

public sealed record ChainReportEntry(ChainOutcome Outcome, RefusalReason? Reason, string Link, string Chain,
    SourcePlace Place)
{
    // What the .editorconfig sections of the tree of the chain say: of its own id, and of the summary.
    public ReportDiagnostic Severity { get; init; }

    public ReportDiagnostic SummarySeverity { get; init; }
}
