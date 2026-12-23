using System.Linq;

namespace LinqLite.Emit;

internal static class AccumulatorTypes
{
    public static bool AreClosed(ChainPlan plan) => plan.Terminal.Arguments
        .Take(1)
        .Select(argument => argument.TypeText)
        .Append(plan.Terminal.ResultType)
        .SelectMany(TypeText.Names)
        .All(name => plan.TypeParameters.All(parameter => parameter.Name != name));
}
