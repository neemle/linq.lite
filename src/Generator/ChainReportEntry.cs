using LinqLite.Emit;

namespace LinqLite.Generator;

public sealed record ChainReportEntry(ChainOutcome Outcome, RefusalReason? Reason, string Link, string Chain,
    SourcePlace Place);
