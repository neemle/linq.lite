using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Answers of a window over a select without a loop of the chain: one count, then the selectors element by index.
internal static class MappedWindow
{
    private const string Counted = "count";
    private const string Position = "position";
    private const string Span = "span";

    public static IEnumerable<CsStatement> Count(ChainShape shape)
    {
        foreach (var statement in WindowTerminal.Counting(shape))
        {
            yield return statement;
        }

        yield return Each(shape, true, _ => null);
        yield return Cs.Return(Cs.Id(Counted));
    }

    public static IEnumerable<CsStatement> ToArray(ChainShape shape)
    {
        foreach (var statement in WindowTerminal.Counting(shape))
        {
            yield return statement;
        }

        var element = shape.Element(shape.TerminalIndex);
        var array = Cs.Id(shape.Accumulator);
        var count = Cs.Id(Counted);
        var empty = EmptyArray.Result(shape, shape.TerminalIndex - 1);
        yield return Cs.If(Cs.Binary(CsOperator.Equal, count, Cs.Literal(0)), Cs.Body(Cs.Return(empty)));
        yield return Cs.Local(Cs.Array(element, 1), shape.Accumulator, NodeFactory.NewArray(element, count));
        yield return Cs.Local(ListBuilderNames.SpanOf(element), Span, array);
        yield return Filling(shape);
        yield return Cs.Return(array);
    }

    public static IEnumerable<CsStatement> ToList(ChainShape shape)
    {
        foreach (var statement in WindowTerminal.Counting(shape))
        {
            yield return statement;
        }

        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var list = Cs.Id(shape.Accumulator);
        var count = Cs.Id(Counted);
        yield return Cs.Local(type, shape.Accumulator, NodeFactory.New(type, count));
        CsStatement[] filled =
        [
            Cs.Statement(ToListNames.Marshal("SetCount").Call(list, count)),
            Cs.Var(Span, ToListNames.Marshal("AsSpan").Call(list)),
            Filling(shape),
        ];
        yield return Cs.If(Cs.Binary(CsOperator.NotEqual, count, Cs.Literal(0)), Cs.Body(filled));
        yield return Cs.Return(list);
    }

    public static IEnumerable<CsStatement> Contains(ChainShape shape)
    {
        foreach (var statement in WindowTerminal.Counting(shape))
        {
            yield return statement;
        }

        var argument = shape.Plan.Terminal.Arguments[0];
        yield return Each(shape, false, value => Cs.If(
            TerminalTest.Comparison(argument, value, Cs.Id(argument.Name)),
            Cs.Body(Cs.Return(Cs.Literal(true)))));
        yield return Cs.Return(Cs.Literal(false));
    }

    private static CsStatement Filling(ChainShape shape)
    {
        var slot = NodeFactory.Index(Cs.Id(Span), Cs.Id(Position));
        return Each(shape, false, value => Cs.Statement(Cs.Assign(slot, value)));
    }

    private static CsStatement Each(ChainShape shape, bool discardLast, Func<CsExpression, CsStatement?> use)
    {
        var position = Cs.Id(Position);
        var body = WindowTerminal.Mapped(shape, WindowTerminal.Offset(position), discardLast, use);
        var more = Cs.Binary(CsOperator.LessThan, position, Cs.Id(Counted));
        var step = new Values<CsExpression>([Cs.PostIncrement(position)]);
        return Cs.For(Cs.ForVar(Position, Cs.Literal(0)), more, step, Cs.Body(body));
    }
}
