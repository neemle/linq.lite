using System.Linq;

namespace LinqLite.Emit;

internal static class AccumulatorTypes
{
    public static bool AreClosed(ChainPlan plan) => !AreFree(plan.Terminal.Kind) || plan.Terminal.Arguments
        .Take(1)
        .Select(argument => argument.TypeText)
        .Append(plan.Terminal.ResultType)
        .All(text => IsClosed(plan, text));

    public static bool IsClosed(ChainPlan plan, string text) =>
        TypeText.Names(text).All(name => plan.TypeParameters.All(parameter => parameter.Name != name));

    private static bool AreFree(TerminalKind kind) =>
        FormSignatures.Of(TerminalForms.Argument(kind)).TypeParameters.Count > 0;
}
