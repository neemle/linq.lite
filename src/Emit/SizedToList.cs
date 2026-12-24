using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class SizedToList
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var list = Cs.Id(shape.Accumulator);
        var length = Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember);
        yield return Cs.Local(TypeText.Parse(shape.Plan.Terminal.ResultType), shape.Accumulator,
            NodeFactory.New(TypeText.Parse(shape.Plan.Terminal.ResultType), length));
        yield return Cs.Statement(ToListNames.Marshal("SetCount").Call(list, length));
        foreach (var statement in SpanFill.Whole(shape, ToListNames.Marshal("AsSpan").Call(list)))
        {
            yield return statement;
        }

        foreach (var statement in exit.Answer(list))
        {
            yield return statement;
        }
    }
}
