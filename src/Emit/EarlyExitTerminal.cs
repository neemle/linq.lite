using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class EarlyExitTerminal
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape) =>
        shape.ReadsByIndex && shape.Cut == 0 && ReadsFront(shape) ? AtEndTerminal.Front(shape) : Scanned(shape);

    private static IEnumerable<CsStatement> Scanned(ChainShape shape)
    {
        var flag = Answers(shape);
        var body = new List<CsStatement>();
        var current = FusedLoop.Stages(shape, shape.Plan.Terminal.Kind == TerminalKind.Any, body);
        TerminalTest.Refuse(shape, current, body);
        body.Add(Cs.Return(flag ? Cs.Literal(true) : Cs.Id(current)));
        foreach (var statement in FusedLoop.Over(shape, body).Concat(After(shape)))
        {
            yield return statement;
        }
    }

    private static bool ReadsFront(ChainShape shape) =>
        shape.Plan.Terminal.Kind is TerminalKind.First or TerminalKind.FirstOrDefault;

    private static bool Answers(ChainShape shape) => TerminalForms.Result(shape.Plan.Terminal.Kind) == ResultForm.Bool;

    private static IEnumerable<CsStatement> After(ChainShape shape) =>
        Answers(shape) ? [Cs.Return(Cs.Literal(false))] : LastExit.MissingAnswer(shape);
}
