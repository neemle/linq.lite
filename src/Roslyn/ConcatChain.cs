using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Roslyn;

internal static class ConcatChain
{
    internal static IEnumerable<ArgumentSyntax> Arguments(InvocationExpressionSyntax call, IMethodSymbol method) =>
        method.ReducedFrom != null ? call.ArgumentList.Arguments : call.ArgumentList.Arguments.Skip(1);
}
