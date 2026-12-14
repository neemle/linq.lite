using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class AtEndTerminal
{
    private const string Length = "length";

    public static IEnumerable<CsStatement> Closed(ChainShape shape) => Statements(shape, LastExit.Closed(shape));

    public static IEnumerable<CsStatement> Pushed(ChainShape shape) => Statements(shape, LastExit.Pushed(shape));

    private static IEnumerable<CsStatement> Statements(ChainShape shape, LastExit exit)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var length = Cs.Id(Length);
        yield return Cs.Var(Length, items.Member(shape.LengthMember));
        var last = Cs.Binary(CsOperator.Subtract, length, Cs.Literal(1));
        var body = new List<CsStatement> { Cs.Var(FusedLoop.Item, NodeFactory.Index(items, last)) };
        var answer = FusedLoop.Between(shape, 0..shape.Stages, FusedLoop.Item, false, body);
        body.AddRange(exit.Answer(Cs.Id(answer)));
        yield return Cs.If(Cs.Binary(CsOperator.NotEqual, length, Cs.Literal(0)), Cs.Body([.. body]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }
}
