// LQL0103: a fully signed assembly keeps its queries on System.Linq, said once where the step would have taken one.
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

internal static class SignedQueryWarning
{
    private const string Message = "The query expressions of this assembly stay on System.Linq: it is fully "
        + "strong-name signed and the package never reads a private key. Public or delay signing keeps the query "
        + "step, and LinqLiteQueryRewrite=false states that System.Linq is wanted";

    public static void Report(SourceProductionContext context, bool strict) => context.ReportDiagnostic(
        Diagnostic.Create(ReportDescriptors.SignedQuery(strict), Location.None, Message));
}
