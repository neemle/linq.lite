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

        return SeesVar(model, site.SpanStart) || ReservedNames.Taken(model.Compilation, cancellationToken)
            || LanguageForms.TakesAttribute(model.Compilation)
            ? RefusalReason.ReservedNameTaken
            : null;
    }

    private static bool SeesVar(SemanticModel model, int position) =>
        model.LookupNamespacesAndTypes(position, name: ReservedNames.Var)
            .Any(found => found is not INamedTypeSymbol { Arity: > 0 });
}
