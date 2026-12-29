using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Answers of a window over a select without a loop of the chain: one count, then the selectors element by index.
internal static class MappedWindow
{
    private const string Counted = "count";
    private const string Position = "position";

    public static IEnumerable<CsStatement> Count(ChainShape shape, TerminalExit exit)
    {
        foreach (var statement in WindowTerminal.Counting(shape))
        {
            yield return statement;
        }

        yield return Each(shape, true, _ => []);
        foreach (var statement in exit.Answer(Cs.Id(Counted)))
        {
            yield return statement;
        }
    }

    public static IEnumerable<CsStatement> ToArray(ChainShape shape, TerminalExit exit)
    {
        foreach (var statement in WindowTerminal.Counting(shape))
        {
            yield return statement;
        }

        var element = shape.Element(shape.TerminalIndex);
        var array = Cs.Id(shape.Accumulator);
        var count = Cs.Id(Counted);
        var empty = EmptyArray.Result(shape, shape.TerminalIndex - 1);
        yield return Cs.If(Cs.Binary(CsOperator.Equal, count, Cs.Literal(0)), Cs.Body([.. exit.Answer(empty)]));
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        yield return Cs.Local(type, shape.Accumulator, NodeFactory.NewArray(element, count));
        foreach (var statement in SpanFill.Window(shape, array))
        {
            yield return statement;
        }

        foreach (var statement in exit.Answer(array))
        {
            yield return statement;
        }
    }

    public static IEnumerable<CsStatement> ToList(ChainShape shape, TerminalExit exit)
    {
        foreach (var statement in WindowTerminal.Counting(shape))
        {
            yield return statement;
        }

        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var list = Cs.Id(shape.Accumulator);
        var count = Cs.Id(Counted);
        yield return Cs.Local(type, shape.Accumulator, NodeFactory.New(type, count));
        CsStatement[] filled = [.. SpanFill.Window(shape, ToListNames.Marshal("AsSpan").Call(list))];
        yield return Cs.If(
            Cs.Binary(CsOperator.NotEqual, count, Cs.Literal(0)),
            Cs.Body(Cs.Statement(ToListNames.Marshal("SetCount").Call(list, count)), filled[0]));
        foreach (var statement in filled[1..].Concat(exit.Answer(list)))
        {
            yield return statement;
        }
    }

    public static IEnumerable<CsStatement> Contains(ChainShape shape, TerminalExit exit)
    {
        foreach (var statement in WindowTerminal.Counting(shape))
        {
            yield return statement;
        }

        var argument = shape.Plan.Terminal.Arguments[0];
        yield return Each(shape, false, value =>
        [
            Cs.If(
                TerminalTest.Comparison(argument, value, Cs.Id(argument.Name)),
                Cs.Body([.. exit.Answer(Cs.Literal(true))])),
        ]);
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    private static CsStatement Each(
        ChainShape shape,
        bool discardLast,
        Func<CsExpression, IEnumerable<CsStatement>> use)
    {
        var position = Cs.Id(Position);
        var body = WindowTerminal.Mapped(shape, WindowTerminal.Offset(position), discardLast, use);
        var more = Cs.Binary(CsOperator.LessThan, position, Cs.Id(Counted));
        var step = new Values<CsExpression>([Arithmetic.Next(position)]);
        return Cs.For(NodeFactory.Counter(Position, Cs.Literal(0)), more, step, Cs.Body(body));
    }
}
