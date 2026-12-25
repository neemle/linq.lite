using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The arguments of a terminal: refused in System.Linq's order, and renamed for the loop where a loop owns the name.
internal static class FrameArguments
{
    private const string Prefix = "given_";

    private static readonly HashSet<string> Taken =
        [CoreNames.Items, CoreNames.Item, CoreNames.Index, CoreNames.Count, CoreNames.Made, SizedSource.Size];

    public static IEnumerable<CsStatement> Checks(SinkNode sink) => sink.Arguments
        .Zip(
            FormSignatures.Of(TerminalForms.Argument(sink.Kind)).Arguments,
            (argument, row) => (argument.Name, row.Checked))
        .Where(pair => pair.Checked)
        .Select(pair => ArgumentChecks.Rejected(pair.Name));

    public static IEnumerable<(CsType Type, string Name)> Declared(SinkNode sink) =>
        sink.Arguments.Select(argument => (TypeText.Parse(argument.TypeText), argument.Name));

    public static IEnumerable<CsExpression> Values(SinkNode sink) =>
        sink.Arguments.Select(argument => Cs.Id(argument.Name));

    // The sink of the loop reads each argument by the name its node gives, so the node carries the new one.
    public static CorePlan InTheLoop(CorePlan plan) => plan with
    {
        Sink = plan.Sink with
        {
            Arguments = EquatableArray.From(plan.Sink.Arguments.Select(argument =>
                Taken.Contains(argument.Name) ? argument with { Name = Prefix + argument.Name } : argument)),
        },
    };
}
