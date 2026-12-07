using Linq.Lite.Contracts;

namespace Linq.Lite.Providers.InMemory.Plans;

/// <summary>Provisional, not final SDK API (17.2): rows supplied to a plan.</summary>
public readonly record struct InMemoryContext<T>(ReadOnlyMemory<T> Rows);

/// <summary>Provisional, not final SDK API (17.2): threshold for the example plan.</summary>
public readonly record struct ThresholdParameters(int Threshold);

/// <summary>Provisional, not final SDK API (17.2): tests whether a row exceeds a threshold.</summary>
public readonly struct WhereGreaterThanAnyPlan : ICompiledScalarPlan<InMemoryContext<int>, ThresholdParameters, bool>
{
    /// <summary>Executes the plan without constructing a query tree.</summary>
    public bool Execute(InMemoryContext<int> context, in ThresholdParameters parameters) => Run(context, in parameters);

    /// <summary>Direct entry point for generated code.</summary>
    public static bool Run(InMemoryContext<int> context, in ThresholdParameters parameters)
    {
        foreach (var value in context.Rows.Span)
        {
            if (value > parameters.Threshold) return true;
        }
        return false;
    }
}
