using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class EarlyExitTerminal
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit) =>
        shape.ReadsByIndex && shape.Cut == 0 && ReadsFront(shape)
            ? AtEndTerminal.Front(shape, exit)
            : Scanned(shape, exit);

    private static IEnumerable<CsStatement> Scanned(ChainShape shape, TerminalExit exit)
    {
        var flag = Answers(shape);
        CsStatement[] Answer(string current) => [.. exit.Answer(flag ? Cs.Literal(true) : Cs.Id(current))];
        return SegmentWalk.Over(
                shape,
                shape.Stages,
                shape.Plan.Terminal.Kind == TerminalKind.Any,
                current => [.. TerminalTest.Refused(shape, current), .. Answer(current)],
                current => TerminalTest.Guarded(shape, current, Answer(current)))
            .Concat(exit.Missing);
    }

    private static bool ReadsFront(ChainShape shape) =>
        shape.Plan.Terminal.Kind is TerminalKind.First or TerminalKind.FirstOrDefault;

    private static bool Answers(ChainShape shape) => TerminalForms.Result(shape.Plan.Terminal.Kind) == ResultForm.Bool;
}
