using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class AtEndTerminal
{
    private const string Length = "length";

    public static IEnumerable<CsStatement> Closed(ChainShape shape) => Statements(shape, LastExit.Closed(shape));

    public static IEnumerable<CsStatement> Pushed(ChainShape shape) => Statements(shape, LastExit.Pushed(shape));

    public static IEnumerable<CsStatement> Front(ChainShape shape)
    {
        var length = Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember);
        yield return Read(shape, length, Cs.Literal(0), value => [Cs.Return(value)]);
        foreach (var statement in LastExit.MissingAnswer(shape))
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Statements(ChainShape shape, LastExit exit)
    {
        var length = Cs.Id(Length);
        yield return Cs.Var(Length, Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember));
        var last = Cs.Binary(CsOperator.Subtract, length, Cs.Literal(1));
        yield return Read(shape, length, last, exit.Answer);
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    private static CsStatement Read(
        ChainShape shape,
        CsExpression length,
        CsExpression position,
        Func<CsExpression, IEnumerable<CsStatement>> answer)
    {
        var item = NodeFactory.Index(Cs.Id(ChainShape.ItemsName), position);
        var body = new List<CsStatement> { Cs.Var(FusedLoop.Item, item) };
        var value = FusedLoop.Between(shape, 0..shape.Stages, FusedLoop.Item, false, body);
        body.AddRange(answer(Cs.Id(value)));
        return Cs.If(Cs.Binary(CsOperator.NotEqual, length, Cs.Literal(0)), Cs.Body([.. body]));
    }
}
