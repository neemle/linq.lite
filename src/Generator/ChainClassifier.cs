using System.Linq;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

internal static class ChainClassifier
{
    public static ChainReportEntry Classify(SemanticModel model, ChainWalk walk, CancellationToken cancellationToken)
    {
        var place = SourcePlace.Of(walk.Links[^1]);
        var text = ChainText.Of(walk);
        if (ReportSyntax.IsQuery(walk.Root))
        {
            return Refused(RefusalReason.QuerySyntax, string.Empty, text, place);
        }

        var attempt = PlanBuilder.Attempt(model, walk, cancellationToken);
        if (attempt.Reason == RefusalReason.ChainTooLong && ForeignLink(model, walk, cancellationToken) is { } foreign)
        {
            return Refused(RefusalReason.LinkOutsideUnitTable, LinkName.Of(foreign), text, place);
        }

        return attempt.Plan is not null
            ? new ChainReportEntry(ChainOutcome.Intercepted, null, string.Empty, text, place)
            : Refused(attempt.Reason!.Value, attempt.Link, text, place);
    }

    public static ChainReportEntry Query(QueryExpressionSyntax query) =>
        new(ChainOutcome.Refused, RefusalReason.QuerySyntax, string.Empty, ReportSyntax.QueryName,
            SourcePlace.Of(query));

    private static InvocationExpressionSyntax? ForeignLink(
        SemanticModel model,
        ChainWalk walk,
        CancellationToken cancellationToken) =>
        walk.Links.FirstOrDefault(link => !ReportSyntax.IsEnumerableCall(model, link, cancellationToken));

    private static ChainReportEntry Refused(RefusalReason reason, string link, string text, SourcePlace place) =>
        new(ChainOutcome.Refused, reason, link, text, place);
}
