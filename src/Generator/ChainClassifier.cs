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
        return attempt.Plan is not null
            ? new ChainReportEntry(ChainOutcome.Intercepted, null, string.Empty, text, place)
            : Refused(attempt.Reason!.Value, attempt.Link, text, place);
    }

    public static ChainReportEntry Query(QueryExpressionSyntax query) =>
        new(ChainOutcome.Refused, RefusalReason.QuerySyntax, string.Empty, ReportSyntax.QueryName,
            SourcePlace.Of(query));

    private static ChainReportEntry Refused(RefusalReason reason, string link, string text, SourcePlace place) =>
        new(ChainOutcome.Refused, reason, link, text, place);
}
