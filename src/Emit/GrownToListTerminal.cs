using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// One Add per element, as new List<T>(source) over a compiler iterator grows: the same Capacity and bytes.
internal static class GrownToListTerminal
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var list = Cs.Id(shape.Accumulator);
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        yield return Cs.Local(type, shape.Accumulator, NodeFactory.New(type));
        // The second body of a wrapped chain reads its parts in order, the first one a source already joined.
        var walked = shape.Compact && shape.Wraps
            ? SegmentWalk.Over(
                shape, shape.Stages, false, item => [Cs.Statement(list.Member("Add").Call(Cs.Id(item)))])
            : Fused(shape, list);
        foreach (var statement in walked.Concat(exit.Answer(list)))
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Fused(ChainShape shape, CsExpression list)
    {
        var body = new List<CsStatement>();
        var current = FusedLoop.Stages(shape, false, body);
        body.Add(Cs.Statement(list.Member("Add").Call(Cs.Id(current))));
        CsStatement Whole(int link) =>
            Cs.Statement(list.Member("AddRange").Call(Cs.Id(shape.Local(link))));
        return FusedLoop.Over(shape, body, Whole);
    }
}
