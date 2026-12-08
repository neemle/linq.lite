using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Plan;
using Neemle.LinqLite.Core.Ports;

namespace Neemle.LinqLite.Roslyn;

/// <summary>What the dry run says of one unit of a site: its id, whether the rules compiled, declined or did not take it, the chain of BCL classes the BCL would have built for it (the value of the report field), and the reason when it was not compiled.</summary>
public sealed record DryRunUnit(SiteId Site, string Status, string Chain, string? Reason);

/// <summary>
/// The dry run of docs/design-stage-composition.md, 15.5 and 10.3: read the chain with the Roslyn front, run the rules over the plan set, write nothing, and report per unit the BCL class chain (`int [] &gt; ArrayWhereIterator &gt; ArrayWhereSelectIterator`),
/// the status and the reason. The rewrite host writes <see cref="FieldName"/> into the report of every site from this, so the report names the classes the new pipeline resolved even where the old planner still decides.
/// </summary>
public static class DryRun
{
    /// <summary>The name of the report field.</summary>
    public const string FieldName = "bclChain";

    public static ImmutableArray<DryRunUnit> Run(InvocationExpressionSyntax root, SemanticModel model, SiteId site, ReadOptions? options = null)
    {
        var outcome = PlanReader.Read(root, model, site, options);
        if (outcome is not PlanRead read) return [new DryRunUnit(site, SiteEvidence.OutOfScopeStatus, "", ((PlanOutOfScope)outcome).Why)];
        var sink = new Collected();
        SiteCompiler.CompileAll(read.Set, sink);
        return [.. sink.Items.Select(e => new DryRunUnit(e.Site, e.Status, e.ChainText, e.Reason))];
    }

    private sealed class Collected : IEvidenceSink
    {
        internal List<SiteEvidence> Items { get; } = [];

        public void Record(SiteEvidence evidence) => Items.Add(evidence);
    }
}
