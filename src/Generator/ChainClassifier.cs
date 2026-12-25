using System.Linq;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

internal static class ChainClassifier
{
    public static ChainReportEntry Classify(
        SemanticModel model,
        ChainWalk walk,
        CancellationToken cancellationToken,
        SyntaxNode? end = null)
    {
        var place = SourcePlace.Of(end ?? walk.Links[^1]);
        var text = ChainText.Of(walk);
        if (ReportSyntax.IsQuery(walk.Root))
        {
            return Refused(RefusalReason.QuerySyntax, string.Empty, text, place);
        }

        var attempt = PlanBuilder.Attempt(model, walk, cancellationToken);
        if (attempt.Reason == RefusalReason.ChainTooLong)
        {
            attempt = AtAnyLength(model, walk, cancellationToken) ?? attempt;
        }

        return attempt.Plan is not null
            ? new ChainReportEntry(ChainOutcome.Intercepted, null, string.Empty, text, place)
            : Refused(attempt.Reason!.Value, attempt.Link, text, place);
    }

    public static ChainReportEntry Query(QueryExpressionSyntax query) =>
        new(ChainOutcome.Refused, RefusalReason.QuerySyntax, string.Empty, ReportSyntax.QueryName,
            SourcePlace.Of(query));

    private static PlanAttempt? AtAnyLength(SemanticModel model, ChainWalk walk, CancellationToken cancellationToken)
    {
        if (PlanBuilder.Root(model, walk, cancellationToken, out _) is null)
        {
            return PlanAttempt.Refuse(RefusalReason.RootTypeNotSupported, string.Empty);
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
