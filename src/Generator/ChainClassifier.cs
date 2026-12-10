using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

internal static class ChainClassifier
{
    public static ChainReportEntry Classify(SemanticModel model, ReportChain chain, CancellationToken cancellationToken)
    {
        var place = SourcePlace.Of(chain.Outermost);
        if (chain.RootIsQuery)
        {
            return Refused(RefusalReason.QuerySyntax, string.Empty, chain, place);
        }

        if (chain.Conditional)
        {
            return Refused(RefusalReason.ChainShapeNotSupported, string.Empty, chain, place);
        }

        if (TableRefusal(model, chain, cancellationToken) is { } table)
        {
            return Refused(table.Reason!.Value, table.Link, chain, place);
        }

        if (model.GetTypeInfo(chain.Root!, cancellationToken).Type is not IArrayTypeSymbol { IsSZArray: true })
        {
            return Refused(RefusalReason.RootTypeNotSupported, string.Empty, chain, place);
        }

        if (ChainWalk.From(chain.Outermost) is not { } walk)
        {
            return Refused(RefusalReason.ChainShapeNotSupported, string.Empty, chain, place);
        }

        var attempt = PlanBuilder.Attempt(model, walk, cancellationToken);
        return attempt.Plan is not null
            ? new ChainReportEntry(ChainOutcome.Intercepted, null, string.Empty, chain.Text, place)
            : Refused(attempt.Reason!.Value, attempt.Link, chain, place);
    }

    public static ChainReportEntry Query(QueryExpressionSyntax query) =>
        new(ChainOutcome.Refused, RefusalReason.QuerySyntax, string.Empty, ReportSyntax.QueryName, SourcePlace.Of(query));

    private static PlanAttempt? TableRefusal(SemanticModel model, ReportChain chain, CancellationToken cancellationToken)
    {
        for (var index = 0; index < chain.Links.Length; index++)
        {
            var link = chain.Links[index];
            var call = LinqCall.Bind(model.GetSymbolInfo(link, cancellationToken).Symbol as IMethodSymbol);
            var isTerminalPosition = index == chain.Links.Length - 1;
            if (isTerminalPosition && call?.Terminal is null && call?.Operator is not null)
            {
                return PlanAttempt.Refuse(RefusalReason.NoTerminal, string.Empty);
            }

            if (isTerminalPosition ? call?.Terminal is null : call?.Operator is null)
            {
                return PlanAttempt.Refuse(RefusalReason.LinkOutsideUnitTable, LinkName.Of(link));
            }
        }

        return null;
    }

    private static ChainReportEntry Refused(RefusalReason reason, string link, ReportChain chain, SourcePlace place) =>
        new(ChainOutcome.Refused, reason, link, chain.Text, place);
}
