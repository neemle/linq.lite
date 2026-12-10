using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Roslyn;

internal sealed class QueryCounter
{
    private readonly List<(QueryKind Kind, ExpressionSyntax Node)> queries = [];

    internal IReadOnlyList<(QueryKind Kind, ExpressionSyntax Node)> Queries => queries;

    internal void Record(QueryKind kind, ExpressionSyntax node) => queries.Add((kind, node));
}
