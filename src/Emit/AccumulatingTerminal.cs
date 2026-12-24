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
        foreach (var segment in Segment.Of(shape.Plan))
        {
            foreach (var statement in segment.Link is { } link ? Item(shape, link) : Walked(shape))
            {
                yield return statement;
            }
        }

        foreach (var statement in exit.Answer(accumulator))
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Walked(ChainShape shape)
    {
        var body = new List<CsStatement>();
        var current = FusedLoop.Stages(shape, Counts(shape), body);
        body.Add(Added(shape, current));
        return FusedLoop.Over(shape, body);
    }

    private static CsStatement[] Item(ChainShape shape, int link) => [Added(shape, shape.Local(link))];

    private static CsStatement Added(ChainShape shape, string current)
    {
        var accumulator = Cs.Id(shape.Accumulator);
        var addend = Counts(shape) ? Cs.Literal(1) : Cs.Id(current);
        return Cs.Statement(Cs.Assign(accumulator,
            NodeFactory.Checked(Cs.Binary(CsOperator.Add, accumulator, addend))));
    }

    private static bool Counts(ChainShape shape) => shape.Plan.Terminal.Kind == TerminalKind.Count;
}
