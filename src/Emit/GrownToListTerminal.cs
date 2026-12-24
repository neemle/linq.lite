using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The reference reads a compiler iterator into new List<T>(source): one Add per element, so the list grows as its
// does. A list sized from the source would have another Capacity, and more bytes where a lambda throws early.
internal static class GrownToListTerminal
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var list = Cs.Id(shape.Accumulator);
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        yield return Cs.Local(type, shape.Accumulator, NodeFactory.New(type));
        var body = new List<CsStatement>();
        var current = FusedLoop.Stages(shape, false, body);
        body.Add(Cs.Statement(list.Member("Add").Call(Cs.Id(current))));
        foreach (var statement in FusedLoop.Over(shape, body).Concat(exit.Answer(list)))
        {
            yield return statement;
        }
    }
}
