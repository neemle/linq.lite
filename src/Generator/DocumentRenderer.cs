using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using LinqLite.Emit;

namespace LinqLite.Generator;

// Texts of the last run by document: Roslyn matches step results by position. A stored dictionary is never changed.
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

        if (plans.Any(plan => plan.Language == LanguageForm.Older))
        {
            sources.Add(PlanSources.Attribute());
        }

        Volatile.Write(ref _texts, next);
        return sources.ToImmutable();
    }
}
