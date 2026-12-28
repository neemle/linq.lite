using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class SizedToList
{
    private const string Length = "length";

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var list = Cs.Id(shape.Accumulator);
        var length = Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember);
        if (shape.Plan.Root == RootKind.Listed)
        {
            yield return NodeFactory.Int(Length, length);
            length = Cs.Id(Length);
        }

        yield return Cs.Local(TypeText.Parse(shape.Plan.Terminal.ResultType), shape.Accumulator,
            NodeFactory.New(TypeText.Parse(shape.Plan.Terminal.ResultType), length));
        yield return Cs.Statement(ToListNames.Marshal("SetCount").Call(list, length));
        var span = ToListNames.Marshal("AsSpan").Call(list);
        foreach (var statement in SizedFill.Statements(shape, span, exit.Answer(list)))
        {
            yield return statement;
        }
    }
}
