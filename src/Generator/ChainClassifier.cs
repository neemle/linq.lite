using System;
using System.Linq;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Generator;

internal static class ChainClassifier
{
    // A chain the report throws on has no entry and takes no other with it; LinqGenerator names it (LQL0102).
    public static T Contained<T>(Func<T> read)
    {
        try
        {
            return read();
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            return default!;
        }
    }

    public static ChainReportEntry Classify(
        SemanticModel model,
        ChainWalk walk,
        Func<SemanticModel, ChainWalk, CancellationToken, PlanAttempt> planner,
        CancellationToken cancellationToken,
        SyntaxNode? end = null,
        Func<Compilation, ChainPlan, bool>? renders = null)
    {
        var place = SourcePlace.Of(end ?? walk.Links[^1]);
        var text = ChainText.Of(walk);
        if (ReportSyntax.IsQuery(walk.Root))
        {
            return Refused(RefusalReason.QuerySyntax, string.Empty, text, place);
        }

        var attempt = planner(model, walk, cancellationToken);
        if (attempt.Reason == RefusalReason.ChainTooLong)
        {
            attempt = AtAnyLength(model, walk, cancellationToken) ?? attempt;
        }

        if (attempt.Plan is not { } plan)
        {
            return Refused(attempt.Reason!.Value, attempt.Link, text, place);
        }

        return (renders ?? Rendering(core: false, ModelCheck.Fault))(model.Compilation, plan)
            ? new ChainReportEntry(ChainOutcome.Intercepted, null, string.Empty, text, place)
            : Refused(RefusalReason.GeneratedCodeNotSound, string.Empty, text, place);
    }

    public static Func<Compilation, ChainPlan, bool> Rendering(bool core, Func<CsDocument, string?> fault) =>
        (compilation, plan) =>
        {
            var optimized = compilation.Options.OptimizationLevel == OptimizationLevel.Release;
            var alone = PlanSources.Configured(EquatableArray.From(new[] { plan }), optimized, core);
            return PlanSources.Render(PlanSources.Group(alone).Single(), fault).Length > 0;
        };

    public static ChainReportEntry Query(QueryExpressionSyntax query) =>
        new(ChainOutcome.Refused, RefusalReason.QuerySyntax, string.Empty, ReportSyntax.QueryName,
            SourcePlace.Of(query));

    // The warning is for a chain the planner takes but for its length, or for a type it cannot write. Past twice
    // the limit only the root and the owner of each link are asked, so that no walk of its types runs deep.
    private static PlanAttempt? AtAnyLength(SemanticModel model, ChainWalk walk, CancellationToken cancellationToken)
    {
        if (walk.Links.Length <= 2 * ChainLimit.CallsBeforeTheLast)
        {
            var planned = PlanBuilder.Planning(model, walk, cancellationToken);
            return planned.Plan is null && planned.Reason != RefusalReason.TypeTextNotSupported ? planned : null;
        }

        if (PlanBuilder.Root(model, walk, cancellationToken, out var unrooted) is null)
        {
            return unrooted;
        }

        return ForeignLink(model, walk, cancellationToken) is { } foreign
            ? PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, LinkName.Of(foreign))
            : null;
    }

    private static SyntaxNode? ForeignLink(
        SemanticModel model,
        ChainWalk walk,
        CancellationToken cancellationToken) =>
        walk.Links.FirstOrDefault(link => LinkSymbol.Of(model, link, cancellationToken) is not { } method
            || !LinqCall.IsEnumerable(method.ContainingType));

    private static ChainReportEntry Refused(RefusalReason reason, string link, string text, SourcePlace place) =>
        new(ChainOutcome.Refused, reason, link, text, place);
}
