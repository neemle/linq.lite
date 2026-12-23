using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Tools;

internal static class FunctionReader
{
    public static IReadOnlyList<FunctionCount> Read(CompilationUnitSyntax unit)
    {
        var functions = unit.DescendantNodes()
            .Where(FunctionKinds.IsFunction)
            .Select(node => Count(node, FunctionNames.Of(node), [node]))
            .ToList();
        var statements = unit.Members.OfType<GlobalStatementSyntax>()
            .Where(global => global.Statement is not LocalFunctionStatementSyntax)
            .ToList<SyntaxNode>();
        if (statements.Count > 0)
        {
            functions.Add(Count(unit, FunctionNames.TopLevel, statements));
        }

        return functions;
    }

    private static FunctionCount Count(SyntaxNode function, string name, IReadOnlyList<SyntaxNode> parts)
    {
        var points = parts.SelectMany(part => Walk(function, part))
            .OrderBy(node => DecisionKinds.Token(node).SpanStart)
            .Select(DecisionKinds.Of)
            .OfType<DecisionPoint>()
            .ToList();
        var first = Line(parts[0].GetFirstToken());
        return new FunctionCount(name, first, Line(parts[^1].GetLastToken()), points);
    }

    private static IEnumerable<SyntaxNode> Walk(SyntaxNode function, SyntaxNode part)
    {
        bool Inside(SyntaxNode node) => node == function || !FunctionKinds.IsFunction(node);
        return part.DescendantNodesAndSelf(Inside).Where(Inside);
    }

    private static int Line(SyntaxToken token)
    {
        return token.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
    }
}
