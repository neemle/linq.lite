using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Integration.Tests;

// The operations of a source text whose overflow behaviour is decided by the project that compiles it.
internal static class OverflowContexts
{
    private static readonly HashSet<SyntaxKind> Operations =
    [
        SyntaxKind.AddExpression,
        SyntaxKind.SubtractExpression,
        SyntaxKind.MultiplyExpression,
        SyntaxKind.AddAssignmentExpression,
        SyntaxKind.SubtractAssignmentExpression,
        SyntaxKind.MultiplyAssignmentExpression,
        SyntaxKind.PreIncrementExpression,
        SyntaxKind.PreDecrementExpression,
        SyntaxKind.PostIncrementExpression,
        SyntaxKind.PostDecrementExpression,
    ];

    private static readonly HashSet<SyntaxKind> Whole =
    [
        SyntaxKind.SByteKeyword,
        SyntaxKind.ByteKeyword,
        SyntaxKind.ShortKeyword,
        SyntaxKind.UShortKeyword,
        SyntaxKind.IntKeyword,
        SyntaxKind.UIntKeyword,
        SyntaxKind.LongKeyword,
        SyntaxKind.ULongKeyword,
        SyntaxKind.CharKeyword,
    ];

    public static List<string> Inherited(string source) =>
    [
        .. CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest)).GetRoot()
            .DescendantNodes()
            .Where(Overflows)
            .Where(node => !node.Ancestors().Any(IsExplicit))
            .Select(node => node.ToString()),
    ];

    private static bool IsExplicit(SyntaxNode node) => node is CheckedExpressionSyntax or CheckedStatementSyntax;

    private static bool Overflows(SyntaxNode node) => node switch
    {
        CastExpressionSyntax { Type: PredefinedTypeSyntax type } => Whole.Contains(type.Keyword.Kind()),
        PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.UnaryMinusExpression } minus =>
            minus.Operand is not LiteralExpressionSyntax,
        _ => Operations.Contains(node.Kind()),
    };
}
