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
        IReadOnlyList<Segment> segments = shape.Segmented ? [new Segment(null)] : Segment.Of(shape.Plan);
        foreach (var segment in segments)
        {
            var part = segment.Link is not { } link ? Walked(shape)
                : shape.IsSequence(link) ? Operand(shape, link)
                : Item(shape, link);
            foreach (var statement in part)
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

    // A list operand is walked as a span, taken where its part starts.
    private static CsStatement[] Operand(ChainShape shape, int link)
    {
        var operand = Cs.Id(shape.Local(link));
        var walked = shape.Plan.Stages[link].OperandRoot == RootKind.List
            ? ToListNames.Marshal("AsSpan").Call(operand)
            : operand;
        var body = Cs.Body(Added(shape, FusedLoop.Item));
        return [Cs.ForEach(shape.Element(0), FusedLoop.Item, walked, body)];
    }

    private static CsStatement[] Item(ChainShape shape, int link) => [Added(shape, shape.Local(link))];

    private static CsStatement Added(ChainShape shape, string current)
    {
        var accumulator = Cs.Id(shape.Accumulator);
        var addend = Counts(shape) ? Cs.Literal(1) : Cs.Id(current);
        return Cs.Statement(Cs.Assign(accumulator,
            NodeFactory.Checked(Cs.Binary(CsOperator.Add, accumulator, addend))));
    }

    private static bool Counts(ChainShape shape) =>
        shape.Plan.Terminal.Kind is TerminalKind.Count or TerminalKind.LongCount;
}
