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

    // The int the bodies read: the argument, or what a System.Index argument comes to.
    public static string IndexName(ChainShape shape) => TerminalForms.CountsFromEnd(shape.Plan.Terminal)
        ? IndexValueTerminal.Wanted
        : shape.Plan.Terminal.Arguments[0].Name;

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
        int? mapped = null) => Scan(shape, shape.Cut, index, answer, mapped);

    public static IEnumerable<CsStatement> Scan(
        ChainShape shape,
        int cut,
        CsExpression index,
        Func<CsExpression, IEnumerable<CsStatement>> answer,
        int? mapped = null)
    {
        var open = OpenCut.Applies(shape);
        var scan = SegmentWalk.Over(shape, cut, false, current =>
        {
            var hit = new List<CsStatement>();
            var value = open
                ? OpenCut.OnTheAnswer(shape, current, hit)
                : FusedLoop.Between(shape, cut..(mapped ?? shape.Stages), current, false, hit);
            hit.AddRange(answer(Cs.Id(value)));
            return
            [
                .. open ? OpenCut.Declared(shape).Concat(OpenCut.InTheScan(shape, current)) : [],
                Cs.If(Cs.Binary(CsOperator.Equal, index, Cs.Literal(0)), Cs.Body([.. hit])),
                Cs.Statement(Cs.PostDecrement(index)),
            ];
        });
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
