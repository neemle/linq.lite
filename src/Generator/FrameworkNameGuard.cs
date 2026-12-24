using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// Whether a consumer or library type takes a name generated code binds, or one the compiler looks up for it.
internal static class FrameworkNameGuard
{
    public static bool Taken(Compilation compilation) =>
        FrameworkNames.Compiled.Any(name => compilation.Assembly.GetTypeByMetadataName(name) is not null)
        || FrameworkNames.All.Any(name => Held(compilation, name, framework: true))
        || FrameworkNames.Rivals.Any(name => Held(compilation, name, framework: false));

    private static bool Held(Compilation compilation, string name, bool framework)
    {
        var parts = name.Split('.');
        var scope = compilation.GlobalNamespace;
        foreach (var part in parts.Take(parts.Length - 1))
        {
            if (Visible(compilation, scope, part, 0).Any())
            {
                return true;
            }

            var next = scope.GetMembers(part).OfType<INamespaceSymbol>().SingleOrDefault();
            if (next is null)
            {
                return false;
            }

            scope = next;
        }

        var last = parts[parts.Length - 1].Split('`');
        var arity = last.Length == 1 ? 0 : int.Parse(last[1], CultureInfo.InvariantCulture);
        var found = Visible(compilation, scope, last[0], arity).ToList();
        if (!framework)
        {
            return found.Count > 0;
        }

        return found.Count > 1
            || found.Any(type => SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, compilation.Assembly))
            || (arity == 0 && scope.GetMembers(last[0]).OfType<INamespaceSymbol>().Any());
    }

    private static IEnumerable<INamedTypeSymbol> Visible(
        Compilation compilation,
        INamespaceSymbol scope,
        string name,
        int arity) =>
        scope.GetTypeMembers(name, arity)
            .Where(type => !type.IsFileLocal && compilation.IsSymbolAccessibleWithin(type, compilation.Assembly));
}
