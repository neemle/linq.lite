using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

// By syntax alone: whether a chain may reach a query, so that only such a chain is walked a second time.
internal static class QuerySyntaxBelow
{
    public static bool Of(InvocationExpressionSyntax call) =>
        Reaches(LinkSource.Receiver(call)) || Reaches(LinkSource.Argument(call));

    private static bool Reaches(ExpressionSyntax? source) => source switch
    {
        null => false,
        InvocationExpressionSyntax inner => Of(inner),
        _ => ReportSyntax.IsQuery(source),
    };
}
