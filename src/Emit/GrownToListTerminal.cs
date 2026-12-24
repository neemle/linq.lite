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
        var walked = SegmentWalk.Over(
            shape, shape.Stages, false, current => [Cs.Statement(list.Member("Add").Call(Cs.Id(current)))]);
        foreach (var statement in walked.Concat(exit.Answer(list)))
        {
            yield return statement;
        }
    }
}
