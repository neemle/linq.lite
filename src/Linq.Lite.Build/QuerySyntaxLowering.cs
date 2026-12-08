using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static class QuerySyntaxLowering
{
    private static bool EnumerableOperation(ISymbol? symbol) => QueryPlanner.IsLinq(symbol) && ((IMethodSymbol)symbol!).ContainingType.ToDisplayString() == "System.Linq.Enumerable";

    // Lowers where / orderby / let / join (also into) / select / group by (also into continuations) over one source. Range variables that outlive a
    // let or join travel in a value tuple (no heap object) and are re-bound by deconstruction in
    // each later lambda. Anything else (typed range variables, multiple from) stays unlowered.
    internal static ExpressionSyntax? Lower(QueryExpressionSyntax query, SemanticModel model)
    {
        if (query.FromClause.Type != null) return null;
        for (var body = query.Body; body != null; body = body.Continuation?.Body)
        {
            if (body.SelectOrGroup is not (SelectClauseSyntax or GroupClauseSyntax)) return null;
            foreach (var clause in body.Clauses)
            {
                switch (clause)
                {
                    case WhereClauseSyntax:
                    case LetClauseSyntax:
                        if (!EnumerableOperation(model.GetQueryClauseInfo(clause).OperationInfo.Symbol)) return null;
                        break;
                    case JoinClauseSyntax join:
                        if (join.Type != null || !EnumerableOperation(model.GetQueryClauseInfo(clause).OperationInfo.Symbol)) return null;
                        break;
                    case FromClauseSyntax more:
                        if (more.Type != null || !EnumerableOperation(model.GetQueryClauseInfo(clause).OperationInfo.Symbol)) return null;
                        break;
                    case OrderByClauseSyntax order:
                        foreach (var ordering in order.Orderings)
                            if (!EnumerableOperation(model.GetSymbolInfo(ordering).Symbol)) return null;
                        break;
                    default: return null;
                }
            }
            var finalSymbol = model.GetSymbolInfo(body.SelectOrGroup).Symbol;
            if (finalSymbol != null && !EnumerableOperation(finalSymbol)) return null;
        }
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
        for (var queryBody = query.Body; queryBody != null; queryBody = queryBody.Continuation?.Body)
        {
            var clauses = queryBody.Clauses;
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
                        var inner = join.Identifier.Text;
                        // A join into a group variable is a GroupJoin: the second parameter of the result selector is the group.
                        var groupName = join.Into?.Identifier.Text;
                        var last = i == clauses.Count - 1 && queryBody.SelectOrGroup is SelectClauseSyntax && queryBody.Continuation == null;
                        var secondName = groupName ?? inner;
                        string resultSelector;
                        if (last)
                        {
                            var select = (SelectClauseSyntax)queryBody.SelectOrGroup;
                            resultSelector = tuple ? $"(__t, {secondName}) => {{ var ({string.Join(", ", names)}) = __t; return {select.Expression}; }}" : $"({names[0]}, {secondName}) => {select.Expression}";
                        }
                        else resultSelector = tuple ? $"(__t, {secondName}) => {{ var ({string.Join(", ", names)}) = __t; return {Tuple(secondName)}; }}" : $"({names[0]}, {secondName}) => {Tuple(secondName)}";
                        text.Append(groupName != null ? ".GroupJoin((" : ".Join((").Append(join.InExpression).Append("), ").Append(Lambda(join.LeftExpression.ToString())).Append(", ")
                            .Append(inner).Append(" => ").Append(join.RightExpression).Append(", ").Append(resultSelector).Append(')');
                        names.Add(secondName);
                        tuple = true;
                        if (last) return SyntaxFactory.ParseExpression(text.ToString());
                        break;
                    case FromClauseSyntax more:
                        {
                            // from x in e1 from y in e2 ...: SelectMany(x => e2, (x, y) => ...), the range variables travelling in the tuple as for let and join.
                            var added = more.Identifier.Text;
                            var finalFrom = i == clauses.Count - 1 && queryBody.SelectOrGroup is SelectClauseSyntax && queryBody.Continuation == null;
                            string selector;
                            if (finalFrom)
                            {
                                var select = (SelectClauseSyntax)queryBody.SelectOrGroup;
                                selector = tuple ? $"(__t, {added}) => {{ var ({string.Join(", ", names)}) = __t; return {select.Expression}; }}" : $"({names[0]}, {added}) => {select.Expression}";
                            }
                            else selector = tuple ? $"(__t, {added}) => {{ var ({string.Join(", ", names)}) = __t; return {Tuple(added)}; }}" : $"({names[0]}, {added}) => {Tuple(added)}";
                            text.Append(".SelectMany(").Append(Lambda("(" + more.Expression + ")")).Append(", ").Append(selector).Append(')');
                            names.Add(added);
                            tuple = true;
                            if (finalFrom) return SyntaxFactory.ParseExpression(text.ToString());
                            break;
                        }
                    case OrderByClauseSyntax order:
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
            if (queryBody.SelectOrGroup is GroupClauseSyntax group)
            {
                // group element by key: GroupBy(key) when the element is the one range variable itself, GroupBy(key, element) otherwise.
                var identity = !tuple && group.GroupExpression is IdentifierNameSyntax element && element.Identifier.Text == names[0];
                text.Append(".GroupBy(").Append(Lambda(group.ByExpression.ToString()));
                if (!identity) text.Append(", ").Append(Lambda(group.GroupExpression.ToString()));
                text.Append(')');
            }
            else text.Append(".Select(").Append(Lambda(((SelectClauseSyntax)queryBody.SelectOrGroup).Expression.ToString())).Append(')');
            if (queryBody.Continuation != null)
            {
                // into g: the rest of the query is a new query over the result, with g as its range variable.
                names.Clear();
                names.Add(queryBody.Continuation.Identifier.Text);
                tuple = false;
            }
        }
        return SyntaxFactory.ParseExpression(text.ToString());
    }
}
