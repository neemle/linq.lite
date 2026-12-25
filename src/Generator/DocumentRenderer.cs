using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using LinqLite.Emit;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Generator;

// Texts of the last run by document: Roslyn matches step results by position. A stored dictionary is never changed.
internal sealed class DocumentRenderer(Func<CsDocument, string?> fault)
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
            var source = Rendered(known, next, document);
            if (source.Text.Length > 0 || source.Failures.Length > 0 || document.Sites.Length == 1)
            {
                sources.Add(source);
                continue;
            }

            sources.AddRange(PlanSources.Apart(document).Select(one => Rendered(known, next, one)));
        }

        if (plans.Any(plan => plan.Language == LanguageForm.Older))
        {
            sources.Add(PlanSources.Attribute());
        }

        Volatile.Write(ref _texts, next);
        return sources.ToImmutable();
    }

    private SourceDocument Rendered(
        Dictionary<PlanDocument, string> known,
        Dictionary<PlanDocument, string> next,
        PlanDocument document)
    {
        try
        {
            var text = known.TryGetValue(document, out var kept) ? kept : PlanSources.Render(document, fault);
            next[document] = text;
            return new SourceDocument(document.Hint, text);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            var failures = document.Sites.Select(site => ChainFailure.Of(site.Terminal.Location.Display, error));
            return new SourceDocument(document.Hint, string.Empty) { Failures = EquatableArray.From(failures) };
        }
    }
}
