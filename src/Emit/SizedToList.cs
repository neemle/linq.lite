using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class SizedToList
{
    private const string Span = "span";
    private const string Index = "index";

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var list = Cs.Id(shape.Accumulator);
        var length = Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember);
        yield return Cs.Local(TypeText.Parse(shape.Plan.Terminal.ResultType), shape.Accumulator,
            NodeFactory.New(TypeText.Parse(shape.Plan.Terminal.ResultType), length));
        yield return Cs.Statement(ToListNames.Marshal("SetCount").Call(list, length));
        yield return Cs.Var(Span, ToListNames.Marshal("AsSpan").Call(list));
        yield return Cs.Var(Index, Cs.Literal(0));
        var body = new List<CsStatement>();
        var last = FusedLoop.Stages(shape, false, body);
        body.Add(Cs.Statement(Cs.Assign(NodeFactory.Index(Cs.Id(Span), Cs.Id(Index)), Cs.Id(last))));
        body.Add(Cs.Statement(Cs.PostIncrement(Cs.Id(Index))));
        foreach (var statement in FusedLoop.Over(shape, body))
        {
            yield return statement;
        }

        foreach (var statement in exit.Answer(list))
        {
            yield return statement;
        }
    }
}
