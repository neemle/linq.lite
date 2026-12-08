using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Second pass (LINQ-99): Count, LongCount and Any of the chunks of an array. Chunk.cs (v10.0.0) checks its arguments when Chunk is called (the source, then a size below one), returns the empty array for an empty array, and otherwise
// returns the iterator that reads the source and allocates one array per chunk. The number of chunks of an array of n elements is ceiling(n / size), and the iterator has no other effect (reading an array has none), so Count
// is that number and Any is whether the array is not empty; the arrays the BCL allocates for its chunks are not observable.
internal static partial class QueryPlanner
{
    private static bool TryChunkCount(IReadOnlyList<Step> steps, string terminal, ITypeSymbol sourceType, ExpressionSyntax cursor, SemanticModel model, int id, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = string.Empty;
        if (steps.Count != 2 || steps[0].Method.Name != "Chunk" || terminal is not ("Count" or "Any") || steps[1].Args.Count != 0 || steps[0].Args.Count != 1 || steps[0].Args[0].NameColon != null) return false;
        if (sourceType is not IArrayTypeSymbol { Rank: 1 } array || array.ElementType.IsAnonymousType || array.ElementType is ITypeParameterSymbol || !UsableType(sourceType)) return false;
        if (steps[0].Parameters[0].Type.SpecialType != SpecialType.System_Int32) return false;
        // The size is evaluated when the call is made, ahead of the Chunk call itself: only a literal or a local has no effect to order.
        var size = steps[0].Args[0].Expression;
        if (!(size is LiteralExpressionSyntax || size is IdentifierNameSyntax && model.GetSymbolInfo(size).Symbol is ILocalSymbol or IParameterSymbol)) return false;
        var returnType = steps[1].Method.ReturnType.SpecialType == SpecialType.System_Int64 ? "long" : steps[1].Method.ReturnType.SpecialType == SpecialType.System_Boolean ? "bool" : "int";
        var body = terminal == "Any" ? "__source.Length != 0" : $"__source.Length == 0 ? 0 : ({returnType})(((long)__source.Length + __size - 1) / __size)";
        helper = $"internal static {returnType} Query{id}({sourceType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)} __source, int __size) {{ global::System.ArgumentNullException.ThrowIfNull(__source, \"source\"); if (__size < 1) throw new global::System.ArgumentOutOfRangeException(\"size\"); return {body}; }}";
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({SourceText(cursor)}, {size})");
        reason = $"{terminal} of the chunks of an array: ceiling(length / size), nothing is allocated";
        return true;
    }
}
