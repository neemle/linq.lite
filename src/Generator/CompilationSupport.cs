using System.Linq;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace LinqLite.Generator;

internal static class CompilationSupport
{
    public static RefusalReason? Refusal(
        SemanticModel model,
        SyntaxNode site,
        ChainPlan plan,
        CancellationToken cancellationToken)
    {
        var version = ((CSharpCompilation)model.Compilation).LanguageVersion;
        if (version < LanguageVersion.CSharp11
            || (version < LanguageVersion.CSharp12 && Emitter.NeedsInlineArrays(plan)))
        {
            return RefusalReason.LanguageVersionNotSupported;
        }

        return SeesVar(model, site.SpanStart) || ReservedNames.Taken(model.Compilation, cancellationToken)
            ? RefusalReason.ReservedNameTaken
            : null;
    }

    private static bool SeesVar(SemanticModel model, int position) =>
        model.LookupNamespacesAndTypes(position, name: ReservedNames.Var)
            .Any(found => found is not INamedTypeSymbol { Arity: > 0 });
}
