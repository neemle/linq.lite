using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using EmitLocation = LinqLite.Emit.Location;

namespace LinqLite.Generator;

internal static class LinkLocation
{
    public static EmitLocation? Of(SemanticModel model, InvocationExpressionSyntax call,
        CancellationToken cancellationToken)
    {
        var location = model.GetInterceptableLocation(call, cancellationToken);
        return location is null || IsDuplicated(model.Compilation, call.SyntaxTree, cancellationToken)
            ? null
            : new EmitLocation(location.Version, location.Data, location.GetDisplayLocation());
    }

    private static bool IsDuplicated(Compilation compilation, SyntaxTree tree, CancellationToken cancellationToken) =>
        compilation.SyntaxTrees.Any(other => other != tree && other.Length == tree.Length
            && other.GetText(cancellationToken).ContentEquals(tree.GetText(cancellationToken)));
}
