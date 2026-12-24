using System.Collections.Concurrent;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using EmitLocation = LinqLite.Emit.Location;

namespace LinqLite.Generator;

internal static class LinkLocation
{
    private static readonly ConditionalWeakTable<Compilation, ConcurrentDictionary<SyntaxTree, bool>> Duplicated =
        new();

    public static EmitLocation? Of(SemanticModel model, InvocationExpressionSyntax call,
        CancellationToken cancellationToken)
    {
        var location = model.GetInterceptableLocation(call, cancellationToken);
        return location is null || IsDuplicated(model.Compilation, call.SyntaxTree, cancellationToken)
            ? null
            : new EmitLocation(location.Version, location.Data, location.GetDisplayLocation());
    }

    private static bool IsDuplicated(Compilation compilation, SyntaxTree tree, CancellationToken cancellationToken) =>
        Duplicated.GetOrCreateValue(compilation)
            .GetOrAdd(tree, asked => HasDouble(compilation, asked, cancellationToken));

    private static bool HasDouble(Compilation compilation, SyntaxTree tree, CancellationToken cancellationToken) =>
        compilation.SyntaxTrees.Any(other => other != tree && other.Length == tree.Length
            && other.GetText(cancellationToken).ContentEquals(tree.GetText(cancellationToken)));
}
