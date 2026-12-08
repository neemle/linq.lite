using Microsoft.CodeAnalysis;

namespace Neemle.LinqLite.Roslyn;

/// <summary>
/// Framework LINQ is identified by the resolved symbol (<c>FrameworkLinq</c>: namespace, one of four classes, framework assembly, Microsoft key token), never by its display name, so a type a project defines with the same name is its own code.
/// This is the audit predicate (FR-013: Generation, PLINQ, async and Queryable are LINQ too, called or used as method groups). The identity itself is the one file <c>FrameworkLinq.cs</c> of the rewrite host, which this project compiles as a link.
/// </summary>
public static class FrameworkLinqSymbols
{
    public static bool IsFrameworkLinq(ISymbol? symbol)
    {
        if (symbol is not IMethodSymbol { ContainingType: { } type } || type.ContainingNamespace is not { Name: "Linq", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } }) return false;
        return type.ContainingAssembly?.Identity is { } identity && FrameworkLinq.IsFramework(FrameworkLinq.Namespace, type.Name, identity.Name, identity.PublicKeyToken.AsSpan());
    }
}
