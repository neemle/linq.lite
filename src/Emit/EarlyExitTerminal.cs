using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class EarlyExitTerminal
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape)
    {
        var flag = Answers(shape);
        var body = new List<CsStatement>();
        var current = FusedLoop.Stages(shape, flag, body);
        body.Add(Cs.Return(flag ? Cs.Literal(true) : Cs.Id(current)));
        yield return FusedLoop.Over(shape, body);
        foreach (var statement in After(shape))
        {
            yield return statement;
        }
    }

    private static bool Answers(ChainShape shape) => TerminalForms.Result(shape.Plan.Terminal.Kind) == ResultForm.Bool;

    private static IEnumerable<CsStatement> After(ChainShape shape) =>
        Answers(shape) ? [Cs.Return(Cs.Literal(false))] : LastExit.MissingAnswer(shape);
}
