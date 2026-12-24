using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class SizedToArray
{
    private const string Length = "length";

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var element = shape.Element(shape.TerminalIndex);
        var array = Cs.Id(shape.Accumulator);
        var length = Cs.Id(Length);
        yield return Cs.Var(Length, Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember));
        if (!EmptyArray.OverArray(shape))
        {
            yield return Cs.If(
                Cs.Binary(CsOperator.Equal, length, Cs.Literal(0)),
                Cs.Body([.. exit.Answer(EmptyArray.Result(shape, shape.TerminalIndex - 1))]));
        }

        yield return Cs.Local(Cs.Array(element, 1), shape.Accumulator, NodeFactory.NewArray(element, length));
        foreach (var statement in SpanFill.Whole(shape, array))
        {
            yield return statement;
        }

        foreach (var statement in exit.Answer(array))
        {
            yield return statement;
        }
    }
}
