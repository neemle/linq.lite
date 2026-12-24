using System;
using System.Collections.Generic;
using System.Linq;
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

    private static IEnumerable<CsStatement> Indexed(ChainShape shape, TerminalExit exit)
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

    // The scan to the element a counter names: the filters count it down and the maps run on the hit alone.
    public static IEnumerable<CsStatement> Scan(
        ChainShape shape,
        CsExpression index,
        Func<CsExpression, IEnumerable<CsStatement>> answer)
    {
        var body = new List<CsStatement>();
        var current = FusedLoop.Between(shape, 0..shape.Cut, FusedLoop.Item, false, body);
        var hit = new List<CsStatement>();
        var open = OpenCut.Applies(shape);
        body.AddRange(open ? OpenCut.Declared(shape).Concat(OpenCut.InTheScan(shape, current)) : []);
        var value = open
            ? OpenCut.OnTheAnswer(shape, current, hit)
            : FusedLoop.Between(shape, shape.Cut..shape.Stages, current, false, hit);
        hit.AddRange(answer(Cs.Id(value)));
        body.Add(Cs.If(Cs.Binary(CsOperator.Equal, index, Cs.Literal(0)), Cs.Body([.. hit])));
        body.Add(Cs.Statement(Cs.PostDecrement(index)));
        var scan = FusedLoop.Over(shape, body);
        return open ? OpenCut.Tests(shape).Concat(scan) : scan;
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
