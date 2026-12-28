using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class FromEndTerminal
{
    private const string Index = "index";

    private const string Kept = "kept";

    public static IEnumerable<CsStatement> Closed(ChainShape shape, TerminalExit exit)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var index = Cs.Id(Index);
        var element = NodeFactory.Index(items, index);
        var tested = new List<CsStatement>();
        FusedLoop.Between(shape, 0..shape.Cut, FusedLoop.Item, false, tested);
        var answered = new List<CsStatement>();
        var last = FusedLoop.Between(shape, shape.Cut..shape.Stages, Kept, false, answered);
        answered.AddRange(exit.Answer(Cs.Id(last)));
        CsStatement[] body =
        [
            .. ReadOnce.Into(Cs.Local(shape.Element(0), FusedLoop.Item, element), tested),
            .. ReadOnce.Into(Cs.Local(shape.Element(0), Kept, element), answered),
        ];
        var start = Arithmetic.Difference(items.Member("Length"), Cs.Literal(1));
        var more = Cs.Binary(CsOperator.GreaterThanOrEqual, index, Cs.Literal(0));
        var step = new Values<CsExpression>([Arithmetic.Previous(index)]);
        yield return Cs.For(NodeFactory.Counter(Index, start), more, step, Cs.Body(body));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }
}
