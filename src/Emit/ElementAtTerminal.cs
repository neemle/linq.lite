using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class ElementAtTerminal
{
    public static IEnumerable<CsStatement> Closed(ChainShape shape) => Statements(shape, LastExit.Closed(shape));

    public static IEnumerable<CsStatement> Pushed(ChainShape shape)
    {
        var seeked = Cs.Local(Cs.Type("int"), IndexName(shape), NodeFactory.This().Member(ChainShape.IndexFieldName));
        return [seeked, .. Statements(shape, LastExit.Pushed(shape))];
    }

    public static IEnumerable<CsStatement> PushedOrScanned(ChainShape shape) =>
        shape.Cut <= shape.Stages ? Pushed(shape) : HeadPush.PushLoop(shape);

    public static string IndexName(ChainShape shape) => shape.Plan.Terminal.Arguments[0].Name;

    private static IEnumerable<CsStatement> Statements(ChainShape shape, LastExit exit) =>
        shape.Emission is TerminalEmission.ElementAtIndexed or TerminalEmission.ElementAtOrDefaultIndexed
            ? Indexed(shape, exit)
            : Counted(shape, exit);

    private static IEnumerable<CsStatement> Indexed(ChainShape shape, LastExit exit)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var index = Cs.Id(IndexName(shape));
        var inside = Cs.Binary(CsOperator.LessThan, index, items.Member(shape.LengthMember));
        var positive = Cs.Binary(CsOperator.GreaterThanOrEqual, index, Cs.Literal(0));
        var body = new List<CsStatement> { Cs.Var(FusedLoop.Item, NodeFactory.Index(items, index)) };
        var value = FusedLoop.Between(shape, 0..shape.Stages, FusedLoop.Item, false, body);
        body.AddRange(exit.Answer(Cs.Id(value)));
        yield return Cs.If(Cs.Binary(CsOperator.AndAlso, positive, inside), Cs.Body([.. body]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Counted(ChainShape shape, LastExit exit)
    {
        var index = Cs.Id(IndexName(shape));
        var body = new List<CsStatement>();
        var current = FusedLoop.Between(shape, 0..shape.Cut, FusedLoop.Item, false, body);
        var hit = new List<CsStatement>();
        var value = FusedLoop.Between(shape, shape.Cut..shape.Stages, current, false, hit);
        hit.AddRange(exit.Answer(Cs.Id(value)));
        body.Add(Cs.If(Cs.Binary(CsOperator.Equal, index, Cs.Literal(0)), Cs.Body([.. hit])));
        body.Add(Cs.Statement(Cs.PostDecrement(index)));
        var scan = FusedLoop.Over(shape, body);
        var positive = Cs.Binary(CsOperator.GreaterThanOrEqual, index, Cs.Literal(0));
        yield return Cs.If(positive, Cs.Body([.. scan]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }
}
