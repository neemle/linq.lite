using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace LinqLite.Integration;

public sealed record IncrementalRun(GeneratorRunResult First, GeneratorRunResult Second)
{
    public ImmutableArray<IncrementalStepRunReason> Reasons(string stepName) =>
        [.. Second.TrackedSteps[stepName].SelectMany(step => step.Outputs).Select(output => output.Reason)];

    public IEnumerable<object?> Values(string stepName) =>
        First.TrackedSteps[stepName].Concat(Second.TrackedSteps[stepName]).SelectMany(step => step.Outputs)
            .Select(output => output.Value);
}
