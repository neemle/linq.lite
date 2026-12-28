using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// TryGetElementAt of the reference: one Prepend shifts the index, a Concat skips by a cheap count, the rest enumerate.
internal static class PartPlaces
{
    private const string Left = "left";
    private const string Shifted = "shifted";
    private const string Named = "place";
    private const string Size = "known";

    public static PartTry At(
        ChainShape shape,
        int end,
        CsExpression index,
        Func<CsExpression, IEnumerable<CsStatement>> answer)
    {
        var part = WrapperPart.Of(shape.Plan, end);
        if (shape.StateAt(end)!.HoldsOnlyCollections)
        {
            return Counted(end, index, left => Segment.Of(shape.Plan, end)
                .SelectMany(segment => Placed(shape, segment, left, answer)));
        }

        if (part.HoldsItems)
        {
            return part.End - part.Start > 1
                ? Counted(end, index, left => Enumerated(shape, end, left, answer))
                : shape.Plan.Stages[part.Start].Operator == OperatorKind.Prepend
                    ? AfterAnItem(shape, part.Start, index, answer)
                : BeforeAnItem(shape, end, index, answer);
        }

        if (part.IsWrapper)
        {
            return Counted(end, index, left => Source(shape, part.Start, left, answer)
                .Concat(Enumerable.Range(part.Start, end - part.Start)
                    .SelectMany(link => Placed(shape, new Segment(link), left, answer))));
        }

        return part.Start == 0 ? Asked(shape, end, index, answer)
            : PartWalk.Filters(shape, part.Start, end)
                ? Counted(end, index, left => PartWalk.Enumerated(
                    shape, end, walked => ElementAtTerminal.Scan(walked, left, answer)).Statements)
            : At(shape, part.Start, index, value => PartWalk.Selected(shape, part, value, answer));
    }

    private static PartTry Asked(
        ChainShape shape,
        int end,
        CsExpression index,
        Func<CsExpression, IEnumerable<CsStatement>> answer,
        TerminalKind kind = TerminalKind.ElementAt)
    {
        var asked = shape.Before(end, kind, new TerminalArgument(Named, "int"));
        return new PartTry([Cs.Block([NodeFactory.Int(Named, index), .. PartWalk.Asked(asked, answer).Statements])]);
    }

    private static PartTry AfterAnItem(
        ChainShape shape,
        int link,
        CsExpression index,
        Func<CsExpression, IEnumerable<CsStatement>> answer)
    {
        var shifted = Shifted + link;
        var item = answer(Cs.Id(shape.Local(link)));
        var source = shape.StateAt(link)!.Kind == UnitKind.IListSkipTake
            ? Asked(shape, link, Cs.Id(shifted), answer, TerminalKind.ElementAtOrDefault)
            : At(shape, link, Cs.Id(shifted), answer);
        return new PartTry(
        [
            Cs.If(Cs.Binary(CsOperator.Equal, index, Cs.Literal(0)), Cs.Body([.. item])),
            Cs.Block([NodeFactory.Int(shifted, Arithmetic.Difference(index, Cs.Literal(1))), .. source.Statements]),
        ]);
    }

    private static PartTry BeforeAnItem(
        ChainShape shape,
        int end,
        CsExpression index,
        Func<CsExpression, IEnumerable<CsStatement>> answer)
    {
        var first = PartEnds.First(shape, end, answer).Statements;
        var later = Counted(end, index, left => Enumerated(shape, end, left, answer)).Statements;
        return new PartTry(
        [
            Cs.If(Cs.Binary(CsOperator.Equal, index, Cs.Literal(0)), Cs.Body([.. first])),
            .. later,
        ]);
    }

    private static PartTry Counted(
        int end,
        CsExpression index,
        Func<CsExpression, IEnumerable<CsStatement>> body)
    {
        var left = Left + end;
        return new PartTry(
        [
            Cs.If(
                Cs.Binary(CsOperator.GreaterThanOrEqual, index, Cs.Literal(0)),
                Cs.Body([NodeFactory.Int(left, index), .. body(Cs.Id(left))])),
        ]);
    }

    private static IEnumerable<CsStatement> Enumerated(
        ChainShape shape,
        int end,
        CsExpression left,
        Func<CsExpression, IEnumerable<CsStatement>> answer) =>
        PartWalk.Enumerated(shape, end, walked => ElementAtTerminal.Scan(walked, end, left, answer)).Statements;

    private static IEnumerable<CsStatement> Source(
        ChainShape shape,
        int end,
        CsExpression left,
        Func<CsExpression, IEnumerable<CsStatement>> answer)
    {
        if (!shape.StateAt(end)!.CheapCount)
        {
            return Enumerated(shape, end, left, answer);
        }

        var (counting, whole) = WrappedTerminal.Cheap(shape.Before(end, TerminalKind.Count));
        var known = Size + end;
        var held = Cs.Id(known);
        var inside = At(shape, end, left, answer);
        CsStatement[] counted =
        [
            NodeFactory.Int(known, Cs.Literal(0)),
            Cs.Block([.. counting, Cs.Statement(Cs.Assign(held, whole))]),
        ];
        return
        [
            Cs.Block(
            [
                .. shape.WalksWindow ? counted : [NodeFactory.Int(known, whole)],
                Cs.If(
                    Cs.Binary(CsOperator.LessThan, left, held),
                    Cs.Body([.. inside.Statements, .. inside.Always ? [] : new[] { Failures.Outside() }])),
                Passed(left, held),
            ]),
        ];
    }

    private static IEnumerable<CsStatement> Placed(
        ChainShape shape,
        Segment segment,
        CsExpression left,
        Func<CsExpression, IEnumerable<CsStatement>> answer)
    {
        if (segment.Link is { } item && shape.IsItem(item))
        {
            var here = Cs.Binary(CsOperator.Equal, left, Cs.Literal(0));
            return [Cs.If(here, Cs.Body([.. answer(Cs.Id(shape.Local(item)))])), Passed(left, Cs.Literal(1))];
        }

        var (held, length) = PartWalk.Collection(shape, segment.Link ?? -1);
        var inside = Cs.Binary(CsOperator.LessThan, NodeFactory.Unsigned(left), NodeFactory.Unsigned(length));
        return [Cs.If(inside, Cs.Body([.. answer(NodeFactory.Index(held, left))])), Passed(left, length)];
    }

    private static CsStatement Passed(CsExpression left, CsExpression count) => Cs.Statement(
        Cs.Assign(left, Arithmetic.Difference(left, count)));
}
