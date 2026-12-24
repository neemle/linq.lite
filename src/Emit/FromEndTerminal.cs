using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class FromEndTerminal
{
    private const string Index = "index";

    public static IEnumerable<CsStatement> Closed(ChainShape shape, TerminalExit exit)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var index = Cs.Id(Index);
        var item = Cs.Id(FusedLoop.Item);
        var read = Cs.Local(shape.Element(0), FusedLoop.Item, NodeFactory.Index(items, index));
        var body = new List<CsStatement> { read };
        FusedLoop.Between(shape, 0..shape.Cut, FusedLoop.Item, false, body);
        body.Add(Cs.Statement(Cs.Assign(item, NodeFactory.Index(items, index))));
        var last = FusedLoop.Between(shape, shape.Cut..shape.Stages, FusedLoop.Item, false, body);
        body.AddRange(exit.Answer(Cs.Id(last)));
        var start = Cs.Binary(CsOperator.Subtract, items.Member("Length"), Cs.Literal(1));
        var more = Cs.Binary(CsOperator.GreaterThanOrEqual, index, Cs.Literal(0));
        var step = new Values<CsExpression>([Cs.PostDecrement(index)]);
        yield return Cs.For(NodeFactory.Counter(Index, start), more, step, Cs.Body([.. body]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }
}
