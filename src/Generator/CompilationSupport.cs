using System.Linq;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace LinqLite.Generator;

internal static class CompilationSupport
{
    public static RefusalReason? Refusal(SemanticModel model, SyntaxNode site, CancellationToken cancellationToken)
    {
        if (((CSharpCompilation)model.Compilation).LanguageVersion < LanguageVersion.CSharp7_3)
        {
            return RefusalReason.LanguageVersionNotSupported;
        }

        return Sees(model, site.SpanStart, ReservedNames.Var)
            || Sees(model, site.SpanStart, FrameworkNames.NativeInteger)
            || ReservedNames.Taken(model.Compilation, cancellationToken)
            || LanguageForms.TakesAttribute(model.Compilation)
            ? RefusalReason.ReservedNameTaken
            : null;
    }

    private static bool Sees(SemanticModel model, int position, string name) =>
        model.LookupNamespacesAndTypes(position, name: name)
            .Any(found => found is not INamedTypeSymbol { Arity: > 0 });
}
