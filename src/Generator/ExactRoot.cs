using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

// The run-time type is the static one: an instance made at the call, or held where nothing else is ever stored.
internal static class ExactRoot
{
    // The names a scope stores to, read once however many of its chains ask.
    private static readonly ConditionalWeakTable<SyntaxNode, ILookup<string, IdentifierNameSyntax>> Stores = new();

    public static bool Is(SemanticModel model, ExpressionSyntax expression, CancellationToken cancellationToken) =>
        ReportSyntax.Unparenthesized(expression) switch
        {
            BaseObjectCreationExpressionSyntax => true,
            var held => model.GetSymbolInfo(held, cancellationToken).Symbol switch
            {
                ILocalSymbol { RefKind: RefKind.None } local => IsKept(model, local, cancellationToken),
                IFieldSymbol { DeclaredAccessibility: Accessibility.Private, IsReadOnly: true } field =>
                    IsKept(model, field, cancellationToken),
                _ => false,
            },
        };

    private static bool IsKept(SemanticModel model, ILocalSymbol local, CancellationToken cancellationToken) =>
        Declarator(local, cancellationToken) is { } declarator
        && IsCreation(model, declarator, local.Type, cancellationToken)
        && !IsStored(model, Scope(declarator), local, cancellationToken);

    private static bool IsKept(SemanticModel model, IFieldSymbol field, CancellationToken cancellationToken) =>
        Declarator(field, cancellationToken) is { } declarator
        && IsCreation(Model(model, declarator), declarator, field.Type, cancellationToken)
        && field.ContainingType.DeclaringSyntaxReferences
            .Select(reference => reference.GetSyntax(cancellationToken))
            .All(part => !IsStored(Model(model, part), part, field, cancellationToken));

    private static VariableDeclaratorSyntax? Declarator(ISymbol symbol, CancellationToken cancellationToken) =>
        symbol.DeclaringSyntaxReferences.Length == 1
            ? symbol.DeclaringSyntaxReferences[0].GetSyntax(cancellationToken) as VariableDeclaratorSyntax
            : null;

    private static SemanticModel Model(SemanticModel model, SyntaxNode node) =>
        node.SyntaxTree == model.SyntaxTree ? model : model.Compilation.GetSemanticModel(node.SyntaxTree);

    private static bool IsCreation(
        SemanticModel model,
        VariableDeclaratorSyntax declarator,
        ITypeSymbol type,
        CancellationToken cancellationToken) =>
        declarator.Initializer is { } initializer
        && ReportSyntax.Unparenthesized(initializer.Value) is BaseObjectCreationExpressionSyntax created
        && SymbolEqualityComparer.Default.Equals(model.GetTypeInfo(created, cancellationToken).Type, type);

    private static SyntaxNode Scope(SyntaxNode declarator)
    {
        var member = declarator.Ancestors().OfType<MemberDeclarationSyntax>().FirstOrDefault();
        return member is null or GlobalStatementSyntax ? declarator.SyntaxTree.GetRoot() : member;
    }

    private static bool IsStored(
        SemanticModel model,
        SyntaxNode scope,
        ISymbol symbol,
        CancellationToken cancellationToken) =>
        Stores.GetValue(scope, Stored)[symbol.Name].Any(name => SymbolEqualityComparer.Default.Equals(
            model.GetSymbolInfo(name, cancellationToken).Symbol?.OriginalDefinition, symbol.OriginalDefinition));

    private static ILookup<string, IdentifierNameSyntax> Stored(SyntaxNode scope) => scope.DescendantNodes()
        .OfType<IdentifierNameSyntax>()
        .Where(IsTarget)
        .ToLookup(name => name.Identifier.ValueText);

    private static bool IsTarget(ExpressionSyntax value)
    {
        while (value.Parent is { } outer && IsSameStore(outer, value))
        {
            value = (ExpressionSyntax)outer;
        }

        return value.Parent switch
        {
            AssignmentExpressionSyntax assignment => assignment.Left == value,
            ArgumentSyntax argument => IsPassedToBeStored(argument),
            RefExpressionSyntax or MakeRefExpressionSyntax => true,
            PrefixUnaryExpressionSyntax unary => !unary.IsKind(SyntaxKind.LogicalNotExpression),
            PostfixUnaryExpressionSyntax => true,
            _ => false,
        };
    }

    private static bool IsSameStore(SyntaxNode outer, ExpressionSyntax value) =>
        outer is ParenthesizedExpressionSyntax
        || outer.IsKind(SyntaxKind.SuppressNullableWarningExpression)
        || (outer is MemberAccessExpressionSyntax member && member.Name == value);

    private static bool IsPassedToBeStored(ArgumentSyntax argument) =>
        argument.RefKindKeyword.IsKind(SyntaxKind.RefKeyword)
        || argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword)
        || (argument.Parent is TupleExpressionSyntax tuple
            && (IsTarget(tuple) || (tuple.Parent is ForEachVariableStatementSyntax loop && loop.Variable == tuple)));
}
