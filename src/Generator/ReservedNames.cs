using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

internal static class ReservedNames
{
    public const string Var = "var";

    private static readonly string[] Parts = Emitter.GeneratedNamespace.Split('.');

    private static readonly ConditionalWeakTable<Compilation, StrongBox<bool>> Known = new();

    private static readonly ConditionalWeakTable<SyntaxTree, StrongBox<bool>> Mentioning = new();

    public static bool Taken(Compilation compilation, CancellationToken cancellationToken) =>
        Known.TryGetValue(compilation, out var known) ? known.Value : Decided(compilation, cancellationToken);

    // A method of its own, so that only a miss makes the callback that holds the token.
    private static bool Decided(Compilation compilation, CancellationToken cancellationToken) =>
        Known.GetValue(compilation, key => new StrongBox<bool>(Find(key, cancellationToken))).Value;

    private static bool Find(Compilation compilation, CancellationToken cancellationToken) =>
        Scopes(compilation).Any(scope => scope.GetTypeMembers(Var, 0).Length > 0
            || scope.GetTypeMembers(FrameworkNames.NativeInteger, 0).Length > 0)
        || Scopes(compilation).Zip(Parts).Any(pair => pair.First.GetTypeMembers(pair.Second, 0).Length > 0)
        || compilation.SyntaxTrees.Any(tree => HidesARootName(compilation, tree, cancellationToken))
        || Scopes(compilation).Skip(Parts.Length).Any(scope => HidesAnImport(compilation, scope))
        || FrameworkNameGuard.Taken(compilation);

    private static bool HidesAnImport(Compilation compilation, INamespaceSymbol scope) =>
        scope.GetNamespaceMembers().Any(inner =>
            FrameworkNameGuard.HidesAnImport(compilation, inner) || HidesAnImport(compilation, inner));

    private static bool HidesARootName(
        Compilation compilation,
        SyntaxTree tree,
        CancellationToken cancellationToken) =>
        Mentions(tree, cancellationToken)
        && compilation.GetSemanticModel(tree)
            .LookupSymbols(tree.GetRoot(cancellationToken).FullSpan.End, name: Parts[0])
            .Any(IsImported);

    private static bool IsImported(ISymbol symbol) => symbol switch
    {
        IAliasSymbol => true,
        INamedTypeSymbol type => type.Arity == 0,
        IMethodSymbol { MethodKind: MethodKind.LocalFunction } => false,
        _ => symbol is { IsStatic: true, ContainingType: not null },
    };

    private static bool Mentions(SyntaxTree tree, CancellationToken cancellationToken) =>
        Mentioning.TryGetValue(tree, out var known) ? known.Value : Read(tree, cancellationToken);

    private static bool Read(SyntaxTree tree, CancellationToken cancellationToken) =>
        Mentioning.GetValue(tree, key => new StrongBox<bool>(
            key.GetText(cancellationToken).ToString().Contains(Parts[0], StringComparison.Ordinal))).Value;

    private static IEnumerable<INamespaceSymbol> Scopes(Compilation compilation)
    {
        var scope = compilation.GlobalNamespace;
        yield return scope;
        foreach (var part in Parts)
        {
            var next = scope.GetMembers(part).OfType<INamespaceSymbol>().SingleOrDefault();
            if (next is null)
            {
                yield break;
            }

            scope = next;
            yield return scope;
        }
    }
}
