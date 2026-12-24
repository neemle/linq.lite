using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

internal static class TargetStandDown
{
    public static void Register(IncrementalGeneratorInitializationContext context,
        IncrementalValueProvider<GeneratorSettings> settings)
    {
        var target = settings
            .Combine(context.CompilationProvider)
            .Select(static (pair, cancellationToken) => Find(pair.Left, pair.Right, cancellationToken));
        context.RegisterSourceOutput(target, Report);
    }

    private static (string Target, ReportDiagnostic Severity)? Find(GeneratorSettings settings,
        Compilation compilation, CancellationToken cancellationToken)
    {
        if (settings.StandDownTarget is not { } target)
        {
            return null;
        }

        var severity = ReportSeverities.OfCompilation(compilation, ReportDescriptors.TargetNotSupportedId,
            cancellationToken);
        var read = severity != ReportDiagnostic.Suppress
            && (severity != ReportDiagnostic.Default || ReportDiagnostics.TargetEnabled(compilation.Options));
        return read
            && compilation.SyntaxTrees.Any(tree => HasChain(compilation.GetSemanticModel(tree), cancellationToken))
                ? (target, severity)
                : null;
    }

    private static bool HasChain(SemanticModel model, CancellationToken cancellationToken) =>
        model.SyntaxTree.GetRoot(cancellationToken).DescendantNodes().Any(node => node switch
        {
            QueryExpressionSyntax => true,
            InvocationExpressionSyntax call =>
                model.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol method
                && IsFrameworkEnumerable(method.ContainingType),
            _ => false,
        });

    // The assembly differs per framework; a type of any other, the consumer's or a library's, is not System.Linq.
    private static bool IsFrameworkEnumerable(INamedTypeSymbol type) =>
        LinqCall.IsNamedEnumerable(type)
        && type.ContainingAssembly.Name is "System.Linq" or "System.Core" or "netstandard";

    private static void Report(SourceProductionContext context, (string Target, ReportDiagnostic Severity)? found)
    {
        if (found is { } unsupported)
        {
            context.ReportDiagnostic(ReportDiagnostics.ForTarget(unsupported.Target, unsupported.Severity));
        }
    }
}
