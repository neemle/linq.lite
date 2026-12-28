using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

internal static class ChainFailures
{
    // Reports the chains whose planning failed and hands on the plans of the others.
    public static IncrementalValuesProvider<ChainPlan> Reported(
        IncrementalGeneratorInitializationContext context,
        IncrementalValuesProvider<PlannedChain> planned)
    {
        var failures = planned
            .Where(static one => one.Failure is not null)
            .Select(static (one, _) => one.Failure!);
        context.RegisterSourceOutput(failures,
            static (output, failure) => output.ReportDiagnostic(failure.ToDiagnostic()));
        return planned.Where(static one => one.Plan is not null).Select(static (one, _) => one.Plan!);
    }
}
