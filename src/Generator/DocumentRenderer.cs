using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using LinqLite.Emit;

namespace LinqLite.Generator;

// Keeps the texts of the last run by document, so a run renders only the documents it has not rendered already. Roslyn
// matches step results by position, and a chain added in one file moves every position after it. A dictionary is never
// changed after it is stored, so runs that overlap only render more than they need to.
internal sealed class DocumentRenderer
{
    private Dictionary<PlanDocument, string> _texts = [];

    public ImmutableArray<SourceDocument> Render(EquatableArray<ChainPlan> plans, CancellationToken cancellationToken)
    {
        var known = Volatile.Read(ref _texts);
        var next = new Dictionary<PlanDocument, string>();
        var sources = ImmutableArray.CreateBuilder<SourceDocument>();
        foreach (var document in PlanSources.Group(plans))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var text = known.TryGetValue(document, out var kept) ? kept : PlanSources.Render(document);
            next[document] = text;
            sources.Add(new SourceDocument(document.Hint, text));
        }

        Volatile.Write(ref _texts, next);
        return sources.ToImmutable();
    }
}
