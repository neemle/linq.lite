using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using LinqLite.Emit;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Generator;

// Sources of the last run by document: Roslyn matches step results by position. A stored dictionary is never changed.
internal sealed class DocumentRenderer(Func<CsDocument, string?> fault)
{
    private ConcurrentDictionary<PlanDocument, SourceDocument> _sources = new();

    public ImmutableArray<SourceDocument> Render(EquatableArray<ChainPlan> plans, CancellationToken cancellationToken)
    {
        var known = Volatile.Read(ref _sources);
        var next = new ConcurrentDictionary<PlanDocument, SourceDocument>();
        var sources = SideBySide
            .Map(PlanSources.Group(plans), document => OfGroup(known, next, document), cancellationToken)
            .SelectMany(static made => made)
            .ToList();
        if (plans.Any(plan => plan.Language == LanguageForm.Older))
        {
            sources.Add(PlanSources.Attribute());
        }

        Volatile.Write(ref _sources, next);
        RenderedTexts.Forget(plans.Concat(known.Keys.SelectMany(static document => document.Sites)));
        return [.. sources];
    }

    private List<SourceDocument> OfGroup(
        ConcurrentDictionary<PlanDocument, SourceDocument> known,
        ConcurrentDictionary<PlanDocument, SourceDocument> next,
        PlanDocument document)
    {
        var source = Rendered(known, next, document);
        return source.Text.Length > 0 || source.Failures.Length > 0 || document.Sites.Length == 1
            ? [source]
            : [.. PlanSources.Apart(document).Select(one => Rendered(known, next, one))];
    }

    private SourceDocument Rendered(
        ConcurrentDictionary<PlanDocument, SourceDocument> known,
        ConcurrentDictionary<PlanDocument, SourceDocument> next,
        PlanDocument document)
    {
        try
        {
            var source = known.TryGetValue(document, out var kept) ? kept : Made(document);
            next[document] = source;
            return source;
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            return Failed(document, site => ChainFailure.Of(site.Terminal.Location.Display, error));
        }
    }

    private SourceDocument Made(PlanDocument document)
    {
        if (RenderedTexts.Taken(document, fault) is { } rendered)
        {
            return new SourceDocument(document.Hint, rendered);
        }

        string? refused = null;
        var text = PlanSources.Render(document, model => refused = fault(model));
        return refused is null || document.Sites.Length > 1
            ? new SourceDocument(document.Hint, text)
            : Failed(document, site => ChainFailure.Unsound(site.Terminal.Location.Display, refused));
    }

    private static SourceDocument Failed(PlanDocument document, Func<ChainPlan, ChainFailure> failure) =>
        new(document.Hint, string.Empty) { Failures = EquatableArray.From(document.Sites.Select(failure)) };
}
