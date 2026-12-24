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
        var body = new List<CsStatement>();
        var current = Cs.Id(FusedLoop.Stages(shape, Counts(shape), body));
        body.Add(Added(shape, Counts(shape) ? Cs.Literal(1) : current));
        foreach (var statement in FusedLoop.Over(shape, body, link => Whole(shape, link)))
        {
            yield return statement;
        }

        foreach (var statement in exit.Answer(accumulator))
        {
            yield return statement;
        }
    }

    private static CsStatement? Whole(ChainShape shape, int link) =>
        Counts(shape) ? Added(shape, WrappedLoop.Length(shape, link)) : null;

    private static CsStatement Added(ChainShape shape, CsExpression addend)
    {
        var accumulator = Cs.Id(shape.Accumulator);
        return Cs.Statement(Cs.Assign(accumulator,
            NodeFactory.Checked(Cs.Binary(CsOperator.Add, accumulator, addend))));
    }

    private static bool Counts(ChainShape shape) => shape.Plan.Terminal.Kind == TerminalKind.Count;
}
