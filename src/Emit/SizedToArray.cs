using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class SizedToArray
{
    private const string Length = "length";
    private const string Span = "span";
    private const string Index = "index";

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
        yield return Cs.Local(ListBuilderNames.SpanOf(element), Span, array);
        yield return Cs.Var(Index, Cs.Literal(0));
        var body = new List<CsStatement>();
        var last = FusedLoop.Stages(shape, false, body);
        body.Add(Cs.Statement(Cs.Assign(NodeFactory.Index(Cs.Id(Span), Cs.Id(Index)), Cs.Id(last))));
        body.Add(Cs.Statement(Cs.PostIncrement(Cs.Id(Index))));
        foreach (var statement in FusedLoop.Over(shape, body))
        {
            yield return statement;
        }

        foreach (var statement in exit.Answer(array))
        {
            yield return statement;
        }
    }
}
