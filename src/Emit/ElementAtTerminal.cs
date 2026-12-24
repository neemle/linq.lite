using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class ElementAtTerminal
{
    public static IEnumerable<CsStatement> Closed(ChainShape shape, TerminalExit exit) =>
        shape.Emission is TerminalEmission.ElementAtIndexed or TerminalEmission.ElementAtOrDefaultIndexed
            ? Indexed(shape, exit)
            : Counted(shape, exit);

    public static string IndexName(ChainShape shape) => shape.Plan.Terminal.Arguments[0].Name;

    public static IEnumerable<CsStatement> Indexed(ChainShape shape, TerminalExit exit)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var index = Cs.Id(IndexName(shape));
        var length = items.Member(shape.LengthMember);
        var inside = Cs.Binary(CsOperator.LessThan, index, length);
        var positive = Cs.Binary(CsOperator.GreaterThanOrEqual, index, Cs.Literal(0));
        var held = shape.Plan.Root == RootKind.Listed
            ? Cs.Binary(CsOperator.LessThan, NodeFactory.Unsigned(index), NodeFactory.Unsigned(length))
            : Cs.Binary(CsOperator.AndAlso, positive, inside);
        var body = new List<CsStatement> { Cs.Var(FusedLoop.Item, NodeFactory.Index(items, index)) };
        var value = FusedLoop.Between(shape, 0..shape.Stages, FusedLoop.Item, false, body);
        body.AddRange(exit.Answer(Cs.Id(value)));
        yield return Cs.If(held, Cs.Body([.. body]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    // The scan to the element a counter names: the filters count it down and the maps run on the hit alone.
    public static IEnumerable<CsStatement> Scan(
        ChainShape shape,
        CsExpression index,
        Func<CsExpression, IEnumerable<CsStatement>> answer,
        int? mapped = null)
    {
        var body = new List<CsStatement>();
        var current = FusedLoop.Between(shape, 0..shape.Cut, FusedLoop.Item, false, body);
        var hit = new List<CsStatement>();
        var value = FusedLoop.Between(shape, shape.Cut..(mapped ?? shape.Stages), current, false, hit);
        hit.AddRange(answer(Cs.Id(value)));
        body.Add(Cs.If(Cs.Binary(CsOperator.Equal, index, Cs.Literal(0)), Cs.Body([.. hit])));
        body.Add(Cs.Statement(Cs.PostDecrement(index)));
        return FusedLoop.Over(shape, body);
    }

    private static IEnumerable<CsStatement> Counted(ChainShape shape, TerminalExit exit)
    {
        var index = Cs.Id(IndexName(shape));
        var scan = Scan(shape, index, exit.Answer);
        var positive = Cs.Binary(CsOperator.GreaterThanOrEqual, index, Cs.Literal(0));
        yield return Cs.If(positive, Cs.Body([.. scan]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }
}
