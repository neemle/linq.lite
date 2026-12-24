using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// Whether the consumer, in source or in a referenced library, has a type or namespace where generated code looks for
// one of the framework's names, or in source a type that the compiler takes for one it needs.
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
            // A type where a namespace is written takes the rest of the name.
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

        // The framework declares its own name once: a second holder is ambiguous, and a source one wins.
        return found.Count > 1
            || found.Any(type => SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, compilation.Assembly))
            || (arity == 0 && scope.GetMembers(last[0]).OfType<INamespaceSymbol>().Any());
    }

    // What code in a generated file can bind: neither another assembly's internal types nor another file's own.
    private static IEnumerable<INamedTypeSymbol> Visible(
        Compilation compilation,
        INamespaceSymbol scope,
        string name,
        int arity) =>
        scope.GetTypeMembers(name, arity)
            .Where(type => !type.IsFileLocal && compilation.IsSymbolAccessibleWithin(type, compilation.Assembly));
}
