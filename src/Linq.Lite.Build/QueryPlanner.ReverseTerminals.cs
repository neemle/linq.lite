using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Ported from dotnet/runtime v10.0.0 System.Linq Reverse.cs and Reverse.SpeedOpt.cs (ReverseIterator.TryGetElementAt, GetCount), with ElementAt.cs and AnyAll.cs; MIT, (c) .NET Foundation and Contributors, see THIRD-PARTY-NOTICES.md.
//
// ElementAt, ElementAtOrDefault and Any directly after the Reverse of an array or a List<T>. ReverseIterator.TryGetElementAt reads the count of an IList source and returns the item at count - index - 1 (an index outside the count is
// not found); Any asks GetCount(onlyIfCheap: true), which is the count of a source that is a collection. (First, Last, Count and Contains are the other end or the same terminal on the source: the rewrite in QueryPlanner.cs.)
internal static partial class QueryPlanner
{
    private static bool TryRewriteReverseTerminal(IReadOnlyList<Step> steps, ExpressionSyntax cursor, ITypeSymbol sourceType, int id, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = string.Empty;
        if (steps.Count != 2 || steps[0].Method.Name != "Reverse" || steps[0].Args.Count != 0 || !(sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType)) || !PlainType(sourceType) || !PlainType(steps[0].Input)) return false;
        var terminalStep = steps[1];
        var terminal = terminalStep.Method.Name;
        string TypeName(ITypeSymbol type) => type.ToDisplayString(TypeFormat);
        var element = TypeName(steps[0].Input);
        if (terminal == "Any" && terminalStep.Args.Count == 0)
        {
            helper = $"internal static bool Query{id}({TypeName(sourceType)} __source)\n{{\nglobal::System.ArgumentNullException.ThrowIfNull(__source, \"source\");\nreturn ((global::System.Collections.Generic.ICollection<{element}>)__source).Count != 0;\n}}";
            replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({SourceText(cursor)})");
            reason = "Any after Reverse of a collection is its cheap count (ReverseIterator.GetCount(onlyIfCheap: true))";
            return true;
        }
        if (terminal is not ("ElementAt" or "ElementAtOrDefault") || terminalStep.Args.Count != 1 || terminalStep.Args[0].NameColon != null || terminalStep.Parameters.Length != 1 || terminalStep.Parameters[0].Type.SpecialType != SpecialType.System_Int32) return false;
        // The index is read after the Reverse call has refused a null source, so it is only a literal or a name here (reading either has no effect).
        if (terminalStep.Args[0].Expression is not (LiteralExpressionSyntax or IdentifierNameSyntax or PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.UnaryMinusExpression, Operand: LiteralExpressionSyntax })) return false;
        var notFound = terminal == "ElementAt" ? "throw new global::System.ArgumentOutOfRangeException(\"index\");" : "return default!;";
        helper = $"internal static {element} Query{id}({TypeName(sourceType)} __source, int __index)\n{{\nglobal::System.ArgumentNullException.ThrowIfNull(__source, \"source\");\n"
            + $"global::System.Collections.Generic.IList<{element}> __list = __source;\nint __count = __list.Count;\nif ((uint)__index < (uint)__count) return __list[__count - __index - 1];\n{notFound}\n}}";
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({SourceText(cursor)}, {terminalStep.Args[0].Expression})");
        reason = "ElementAt after Reverse of a list is the item at count - index - 1 (ReverseIterator.TryGetElementAt)";
        return true;
    }
}
