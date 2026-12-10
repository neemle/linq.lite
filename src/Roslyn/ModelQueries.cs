using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Roslyn;

internal sealed class ModelQueries(SemanticModel model, QueryCounter? counter = null)
{
    internal Compilation Compilation => model.Compilation;

    internal ISymbol? Symbol(ExpressionSyntax node)
    {
        counter?.Record(QueryKind.Symbol, node);
        return model.GetSymbolInfo(node).Symbol;
    }

    internal ITypeSymbol? Type(ExpressionSyntax node)
    {
        counter?.Record(QueryKind.Type, node);
        return model.GetTypeInfo(node).Type;
    }

    internal Conversion Conversion(ExpressionSyntax node)
    {
        counter?.Record(QueryKind.Conversion, node);
        return model.GetConversion(node);
    }

    internal Conversion Classify(ExpressionSyntax expression, ITypeSymbol type)
    {
        counter?.Record(QueryKind.Classification, expression);
        return model.ClassifyConversion(expression, type);
    }
}
