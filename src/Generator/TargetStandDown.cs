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

    private static string? Find(GeneratorSettings settings, Compilation compilation,
        CancellationToken cancellationToken) =>
        settings.StandDownTarget is { } target
        && ReportDiagnostics.TargetEnabled(compilation.Options)
        && compilation.SyntaxTrees.Any(tree => HasChain(compilation.GetSemanticModel(tree), cancellationToken))
            ? target
            : null;

    private static bool HasChain(SemanticModel model, CancellationToken cancellationToken) =>
        model.SyntaxTree.GetRoot(cancellationToken).DescendantNodes().Any(node => node switch
        {
            QueryExpressionSyntax => true,
            InvocationExpressionSyntax call =>
                model.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol method
                && IsFrameworkEnumerable(method.ContainingType, model.Compilation),
            _ => false,
        });

    // By name, since the assembly differs per framework; a type the consumer declares itself is not System.Linq.
    private static bool IsFrameworkEnumerable(INamedTypeSymbol type, Compilation compilation) =>
        LinqCall.IsNamedEnumerable(type)
        && !SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, compilation.Assembly);

    private static void Report(SourceProductionContext context, string? target)
    {
        if (target is not null)
        {
            context.ReportDiagnostic(ReportDiagnostics.ForTarget(target));
        }
    }
}
