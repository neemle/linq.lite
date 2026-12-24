using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class AccumulatingTerminal
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var accumulator = Cs.Id(shape.Accumulator);
        yield return Cs.Local(TypeText.Parse(shape.Plan.Terminal.ResultType), shape.Accumulator, Cs.Literal(0));
        foreach (var statement in SegmentWalk.Over(shape, Counts(shape), current => [Added(shape, current)]))
        {
            yield return statement;
        }

        foreach (var statement in exit.Answer(accumulator))
        {
            yield return statement;
        }
    }

    private static CsStatement Added(ChainShape shape, string current)
    {
        var accumulator = Cs.Id(shape.Accumulator);
        var addend = Counts(shape) ? Cs.Literal(1) : Cs.Id(current);
        return Cs.Statement(Cs.Assign(accumulator,
            NodeFactory.Checked(Cs.Binary(CsOperator.Add, accumulator, addend))));
    }

    private static bool Counts(ChainShape shape) => shape.Plan.Terminal.Kind == TerminalKind.Count;
}
