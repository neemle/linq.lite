using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static class QuerySyntaxLowering
{
    // Restrict lowering to one range variable; transparent identifiers require a separate plan.
    internal static ExpressionSyntax? Lower(QueryExpressionSyntax query, SemanticModel model)
    {
        if (query.FromClause.Type != null || query.Body.Continuation != null || query.Body.SelectOrGroup is not SelectClauseSyntax select) return null;
        if (query.Body.Clauses.Any(c => c is not WhereClauseSyntax and not OrderByClauseSyntax)) return null;
        foreach (var clause in query.Body.Clauses)
        {
            if (clause is OrderByClauseSyntax order)
            {
                foreach (var ordering in order.Orderings)
                {
                    var symbol = model.GetSymbolInfo(ordering).Symbol;
                    if (!QueryPlanner.IsLinq(symbol) || ((IMethodSymbol)symbol!).ContainingType.ToDisplayString() != "System.Linq.Enumerable") return null;
                }
            }
            else
            {
                var symbol = model.GetQueryClauseInfo(clause).OperationInfo.Symbol;
                if (!QueryPlanner.IsLinq(symbol) || ((IMethodSymbol)symbol!).ContainingType.ToDisplayString() != "System.Linq.Enumerable") return null;
            }
        }
        var selectSymbol = model.GetSymbolInfo(select).Symbol;
        if (selectSymbol != null && (!QueryPlanner.IsLinq(selectSymbol) || ((IMethodSymbol)selectSymbol).ContainingType.ToDisplayString() != "System.Linq.Enumerable")) return null;
        var variable = query.FromClause.Identifier.Text;
        var text = new StringBuilder("(").Append(query.FromClause.Expression.ToString()).Append(')');
        foreach (var clause in query.Body.Clauses)
        {
            if (clause is WhereClauseSyntax where) text.Append(".Where(").Append(variable).Append(" => ").Append(where.Condition).Append(')');
            else if (clause is OrderByClauseSyntax order)
            {
                var first = true;
                foreach (var key in order.Orderings)
                {
                    text.Append(first ? ".OrderBy" : ".ThenBy");
                    if (key.AscendingOrDescendingKeyword.IsKind(SyntaxKind.DescendingKeyword)) text.Append("Descending");
                    text.Append('(').Append(variable).Append(" => ").Append(key.Expression).Append(')');
                    first = false;
                }
            }
        }
        text.Append(".Select(").Append(variable).Append(" => ").Append(select.Expression).Append(')');
        return SyntaxFactory.ParseExpression(text.ToString());
    }
}
