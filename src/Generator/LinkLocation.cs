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
        return location is null || DuplicatedTrees.Of(model.Compilation, cancellationToken).Contains(call.SyntaxTree)
            ? null
            : new EmitLocation(location.Version, location.Data, location.GetDisplayLocation());
    }
}
