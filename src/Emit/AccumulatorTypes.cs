using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

internal static class AccumulatorTypes
{
    public static bool AreClosed(ChainPlan plan) => !AreFree(plan.Terminal.Kind) || Free(plan.Terminal)
        .All(text => IsClosed(plan, text));

    private static IEnumerable<string> Free(Terminal terminal) => TerminalForms.Reduces(terminal.Kind)
        ? terminal.Arguments.Take(1).Select(_ => Reductions.Accumulated(terminal))
        : terminal.Arguments.Take(1).Select(argument => argument.TypeText).Append(terminal.ResultType);

    public static bool IsClosed(ChainPlan plan, string text) =>
        TypeText.Names(text).All(name => plan.TypeParameters.All(parameter => parameter.Name != name));

    private static bool AreFree(TerminalKind kind) =>
        FormSignatures.Of(TerminalForms.Argument(kind)).TypeParameters.Count > 0;
}
