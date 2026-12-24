using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// ElementAt and Last(predicate) of a bare IList<T>: its own indexer answers, from the end for the last match.
internal static class ListedTerminal
{
    private const string Position = "position";

    public static IEnumerable<CsStatement> At(ChainShape shape, TerminalExit exit) => exit.Answer(
        NodeFactory.Index(Cs.Id(ChainShape.ItemsName), Cs.Id(ElementAtTerminal.IndexName(shape))));

    public static IEnumerable<CsStatement> LastMatch(ChainShape shape, TerminalExit exit)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var position = Cs.Id(Position);
        var body = new List<CsStatement> { Cs.Var(FusedLoop.Item, NodeFactory.Index(items, position)) };
        TerminalTest.Refuse(shape, FusedLoop.Item, body);
        body.AddRange(exit.Answer(Cs.Id(FusedLoop.Item)));
        var start = Cs.Binary(CsOperator.Subtract, items.Member(shape.LengthMember), Cs.Literal(1));
        var more = Cs.Binary(CsOperator.GreaterThanOrEqual, position, Cs.Literal(0));
        var step = new Values<CsExpression>([Cs.PostDecrement(position)]);
        yield return Cs.For(Cs.ForVar(Position, start), more, step, Cs.Body([.. body]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }
}
