using System.Collections.Generic;
using System.Linq;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace LinqLite.Generator;

internal static class CompilationSupport
{
    private const string Var = "var";

    private static readonly string[] Parts = Emitter.GeneratedNamespace.Split('.');

    public static RefusalReason? Refusal(SemanticModel model, SyntaxNode site, ChainPlan plan)
    {
        var version = ((CSharpCompilation)model.Compilation).LanguageVersion;
        if (version < LanguageVersion.CSharp11
            || (version < LanguageVersion.CSharp12 && Emitter.NeedsInlineArrays(plan)))
        {
            return RefusalReason.LanguageVersionNotSupported;
        }

        return TakesVar(model, site.SpanStart) || TakesNamespace(model, site.SpanStart)
            || TakesFrameworkName(model.Compilation)
            ? RefusalReason.ReservedNameTaken
            : null;
    }

    // A source type wins over the framework type of the same full name, even behind 'global::'.
    private static bool TakesFrameworkName(Compilation compilation) =>
        FrameworkNames.All.Any(name => compilation.Assembly.GetTypeByMetadataName(name) is not null);

    private static bool TakesVar(SemanticModel model, int position) =>
        model.LookupNamespacesAndTypes(position, name: Var).Any(found => found is not INamedTypeSymbol { Arity: > 0 })
        || Scopes(model.Compilation).Any(scope => scope.GetTypeMembers(Var, 0).Length > 0);

    private static bool TakesNamespace(SemanticModel model, int position) =>
        model.LookupNamespacesAndTypes(position, name: Parts[0]).OfType<IAliasSymbol>().Any()
        || Scopes(model.Compilation).Zip(Parts, (scope, part) => scope.GetTypeMembers(part, 0).Length > 0)
            .Any(taken => taken);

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
