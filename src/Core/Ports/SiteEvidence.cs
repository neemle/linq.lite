// The evidence port of docs/design-stage-composition.md, 2.3.
using System.Collections.Immutable;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Core.Ports;

/// <summary>
/// What the core says about one site, for the report: the chain as BCL class names from the source up, the rungs of the ladder the terminal took, the elisions applied, the lambda strategy the plan asked for, and whether the site is compiled, declined
/// (with the BCL file and member) or out of scope (with the reason). Deterministic: the same plan gives the same evidence.
/// </summary>
public sealed record SiteEvidence(SiteId Site, ImmutableArray<string> Chain, ImmutableArray<string> Rungs, ImmutableArray<string> Elisions, string Status, string? Reason)
{
    public const string CompiledStatus = "Compiled";
    public const string DeclinedStatus = "Declined";
    public const string OutOfScopeStatus = "OutOfScope";

    /// <summary>The chain as one line: `T[] > ArrayWhereIterator > ArraySelectIterator`.</summary>
    public string ChainText => string.Join(" > ", Chain);
}
