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
        !BindsLinq(compilation)
        || Doubled(compilation)
        || FrameworkNames.Compiled.Any(name => compilation.Assembly.GetTypeByMetadataName(name) is not null)
        || Written(compilation).Any(name => Held(compilation, name, framework: true))
        || FrameworkNames.Rivals.Any(name => Held(compilation, name, framework: false));

    public static bool Doubled(Compilation compilation) => FrameworkNames.Warned.Any(name =>
        compilation.GetTypesByMetadataName(name).Count(type => type.DeclaredAccessibility == Accessibility.Public
            && !SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, compilation.Assembly)) > 1);

    public static bool HidesAnImport(Compilation compilation, INamespaceSymbol scope) =>
        FrameworkNames.Unqualified.Any(name => Named(compilation, scope, name).Count > 0);

    public static IEnumerable<INamedTypeSymbol> Visible(
        Compilation compilation,
        INamespaceSymbol scope,
        string name,
        int arity) =>
        scope.GetTypeMembers(name, arity)
            .Where(type => !type.IsFileLocal && compilation.IsSymbolAccessibleWithin(type, compilation.Assembly));

    private static IEnumerable<string> Written(Compilation compilation) =>
        LanguageForms.Of(compilation) == LanguageForm.Current
            ? FrameworkNames.All.Where(name => name != FrameworkNames.KeywordedType)
            : FrameworkNames.All;

    private static bool BindsLinq(Compilation compilation) =>
        Inner(compilation.GlobalNamespace, "System")
            .SelectMany(space => Inner(space, "Linq"))
            .SelectMany(space => Visible(compilation, space, "Enumerable", 0))
            .Any(LinqCall.IsEnumerable);

    private static IEnumerable<INamespaceSymbol> Inner(INamespaceSymbol scope, string name) =>
        scope.GetMembers(name).OfType<INamespaceSymbol>();

    private static List<INamedTypeSymbol> Named(Compilation compilation, INamespaceSymbol scope, string name)
    {
        var parts = name.Split('`');
        var arity = parts.Length == 1 ? 0 : int.Parse(parts[1], CultureInfo.InvariantCulture);
        return Visible(compilation, scope, parts[0], arity).ToList();
    }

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

            var next = Inner(scope, part).SingleOrDefault();
            if (next is null)
            {
                return false;
            }

            scope = next;
        }

        var last = parts[parts.Length - 1];
        var found = Named(compilation, scope, last);
        if (!framework)
        {
            return found.Count > 0;
        }

        return found.Count > 1
            || found.Any(type => SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, compilation.Assembly))
            || Inner(scope, last).Any();
    }
}
