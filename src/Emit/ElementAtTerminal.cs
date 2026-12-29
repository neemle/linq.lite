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

    public static string IndexName(ChainShape shape) => TerminalForms.CountsFromEnd(shape.Plan.Terminal)
        ? IndexValueTerminal.Wanted
        : shape.Plan.Terminal.Arguments[0].Name;

    public static IEnumerable<CsStatement> Indexed(ChainShape shape, TerminalExit exit)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var index = Cs.Id(IndexName(shape));
        var length = items.Member(shape.LengthMember);
        var held = Cs.Binary(CsOperator.LessThan, NodeFactory.Unsigned(index), NodeFactory.Unsigned(length));
        var body = new List<CsStatement>();
        var value = FusedLoop.Between(shape, 0..shape.Stages, FusedLoop.Item, false, body);
        body.AddRange(exit.Answer(Cs.Id(value)));
        var read = Cs.Local(shape.Element(0), FusedLoop.Item, NodeFactory.Index(items, index));
        yield return Cs.If(held, Cs.Body(ReadOnce.Into(read, body)));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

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
                Cs.Statement(Arithmetic.Previous(index)),
            ];
        });
        return open ? OpenCut.Tests(shape).Concat(scan) : scan;
    }

    private static IEnumerable<CsStatement> Counted(ChainShape shape, TerminalExit exit)
    {
        var index = Cs.Id(IndexName(shape));
        var scan = Scan(shape, index, exit.Answer);
        yield return Cs.If(Reached(shape, index), Cs.Body([.. scan]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    // A lone Prepend of the reference takes one off the index unchecked, so past the lowest int the walk is entered.
    private static CsExpression Reached(ChainShape shape, CsExpression index)
    {
        var positive = Cs.Binary(CsOperator.GreaterThanOrEqual, index, Cs.Literal(0));
        var part = WrapperPart.Of(shape.Plan, shape.TerminalIndex);
        var shifts = part.HoldsItems && part.End - part.Start == 1
            && shape.Plan.Stages[part.Start].Operator == OperatorKind.Prepend
            && !TerminalForms.CountsFromEnd(shape.Plan.Terminal);
        var lowest = NodeFactory.TypeReference(Cs.Type("int")).Member("MinValue");
        return shifts
            ? Cs.Binary(CsOperator.OrElse, positive, Cs.Binary(CsOperator.Equal, index, lowest))
            : positive;
    }
}
