using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static class QuerySyntaxLowering
{
    private static bool EnumerableOperation(ISymbol? symbol) => QueryPlanner.IsLinq(symbol) && ((IMethodSymbol)symbol!).ContainingType.ToDisplayString() == "System.Linq.Enumerable";

    // Lowers where / orderby / let / join / select over one source. Range variables that outlive a
    // let or join travel in a value tuple (no heap object) and are re-bound by deconstruction in
    // each later lambda. Anything else (group, into, typed range variables, multiple from) stays unlowered.
    internal static ExpressionSyntax? Lower(QueryExpressionSyntax query, SemanticModel model)
    {
        if (query.FromClause.Type != null || query.Body.Continuation != null || query.Body.SelectOrGroup is not SelectClauseSyntax select) return null;
        foreach (var clause in query.Body.Clauses)
        {
            switch (clause)
            {
                case WhereClauseSyntax:
                    if (!EnumerableOperation(model.GetQueryClauseInfo(clause).OperationInfo.Symbol)) return null;
                    break;
                case LetClauseSyntax:
                    if (!EnumerableOperation(model.GetQueryClauseInfo(clause).OperationInfo.Symbol)) return null;
                    break;
                case JoinClauseSyntax join:
                    if (join.Type != null || join.Into != null || !EnumerableOperation(model.GetQueryClauseInfo(clause).OperationInfo.Symbol)) return null;
                    break;
                case OrderByClauseSyntax order:
                    foreach (var ordering in order.Orderings)
                        if (!EnumerableOperation(model.GetSymbolInfo(ordering).Symbol)) return null;
                    break;
                default: return null;
            }
        }
        var selectSymbol = model.GetSymbolInfo(select).Symbol;
        if (selectSymbol != null && !EnumerableOperation(selectSymbol)) return null;
        var names = new List<string> { query.FromClause.Identifier.Text };
        var tuple = false;
        string Lambda(string body) => !tuple ? $"{names[0]} => {body}" : $"__t => {{ var ({string.Join(", ", names)}) = __t; return {body}; }}";
        string Tuple(string? addedName = null, string? addedExpression = null)
        {
            var items = names.Select(n => $"{n}: {n}").ToList();
            if (addedName != null) items.Add($"{addedName}: {addedExpression ?? addedName}");
            return "(" + string.Join(", ", items) + ")";
        }
        var text = new StringBuilder("(").Append(query.FromClause.Expression.ToString()).Append(')');
        var clauses = query.Body.Clauses;
        for (var i = 0; i < clauses.Count; i++)
        {
            switch (clauses[i])
            {
                case WhereClauseSyntax where:
                    text.Append(".Where(").Append(Lambda(where.Condition.ToString())).Append(')');
                    break;
                case LetClauseSyntax let:
                    text.Append(".Select(").Append(Lambda(Tuple(let.Identifier.Text, "(" + let.Expression + ")"))).Append(')');
                    names.Add(let.Identifier.Text);
                    tuple = true;
                    break;
                case JoinClauseSyntax join:
                {
                    var inner = join.Identifier.Text;
                    var last = i == clauses.Count - 1;
                    string resultSelector;
                    if (last) resultSelector = tuple ? $"(__t, {inner}) => {{ var ({string.Join(", ", names)}) = __t; return {select.Expression}; }}" : $"({names[0]}, {inner}) => {select.Expression}";
                    else resultSelector = tuple ? $"(__t, {inner}) => {{ var ({string.Join(", ", names)}) = __t; return {Tuple(inner)}; }}" : $"({names[0]}, {inner}) => {Tuple(inner)}";
                    text.Append(".Join((").Append(join.InExpression).Append("), ").Append(Lambda(join.LeftExpression.ToString())).Append(", ")
                        .Append(inner).Append(" => ").Append(join.RightExpression).Append(", ").Append(resultSelector).Append(')');
                    names.Add(inner);
                    tuple = true;
                    if (last) return SyntaxFactory.ParseExpression(text.ToString());
                    break;
                }
                case OrderByClauseSyntax order:
                {
                    var first = true;
                    foreach (var key in order.Orderings)
                    {
                        text.Append(first ? ".OrderBy" : ".ThenBy");
                        if (key.AscendingOrDescendingKeyword.IsKind(SyntaxKind.DescendingKeyword)) text.Append("Descending");
                        text.Append('(').Append(Lambda(key.Expression.ToString())).Append(')');
                        first = false;
                    }
                    break;
                }
            }
        }
        text.Append(".Select(").Append(Lambda(select.Expression.ToString())).Append(')');
        return SyntaxFactory.ParseExpression(text.ToString());
    }
}
