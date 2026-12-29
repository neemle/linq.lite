using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Single, ElementAt and Last(predicate) of a bare IList<T>: its count and its own indexer answer.
internal static class ListedTerminal
{
    private const string Position = "position";
    private const string Counted = "count";

    public static IEnumerable<CsStatement> At(ChainShape shape, TerminalExit exit) => exit.Answer(
        NodeFactory.Index(Cs.Id(ChainShape.ItemsName), Cs.Id(ElementAtTerminal.IndexName(shape))));

    public static IEnumerable<CsStatement> Single(ChainShape shape, TerminalExit exit)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var count = Cs.Id(Counted);
        yield return NodeFactory.Int(Counted, items.Member(shape.LengthMember));
        yield return Cs.If(
            Cs.Binary(CsOperator.Equal, count, Cs.Literal(1)),
            Cs.Body([.. exit.Answer(NodeFactory.Index(items, Cs.Literal(0)))]));
        yield return Cs.If(Cs.Binary(CsOperator.Equal, count, Cs.Literal(0)), Cs.Body([.. exit.Missing]));
        yield return Failures.Second(shape);
    }

    public static IEnumerable<CsStatement> LastMatch(ChainShape shape, TerminalExit exit)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var position = Cs.Id(Position);
        var read = NodeFactory.Index(items, position);
        var body = new List<CsStatement> { Cs.Local(shape.Element(0), FusedLoop.Item, read) };
        body.AddRange(TerminalTest.Refused(shape, FusedLoop.Item));
        body.AddRange(exit.Answer(Cs.Id(FusedLoop.Item)));
        var start = Arithmetic.Difference(items.Member(shape.LengthMember), Cs.Literal(1));
        var more = Cs.Binary(CsOperator.GreaterThanOrEqual, position, Cs.Literal(0));
        var step = new Values<CsExpression>([Arithmetic.Previous(position)]);
        yield return Cs.For(NodeFactory.Counter(Position, start), more, step, Cs.Body([.. body]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }
}
