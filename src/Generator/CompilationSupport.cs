using System.Collections.Generic;
using System.Linq;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace LinqLite.Generator;

internal static class CompilationSupport
{
    private static readonly string[] Parts = Emitter.GeneratedNamespace.Split('.');

    public static RefusalReason? Refusal(SemanticModel model, SyntaxNode site, ChainPlan plan)
    {
        var version = ((CSharpCompilation)model.Compilation).LanguageVersion;
        if (version < LanguageVersion.CSharp11
            || (version < LanguageVersion.CSharp12 && Emitter.NeedsInlineArrays(plan)))
        {
            return RefusalReason.LanguageVersionNotSupported;
        }

        return TakesNamespace(model, site.SpanStart) || FrameworkNameGuard.Taken(model.Compilation)
            ? RefusalReason.ReservedNameTaken
            : null;
    }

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
