using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The terminals a Concat2Iterator answers itself, by the calls it makes on its two sources, in its order.
internal static class ConcatCalls
{
    private const string Size = "size";
    private const string More = "more";

    private static readonly Dictionary<TerminalKind, Func<ChainShape, IEnumerable<CsStatement>>> Answers = new()
    {
        { TerminalKind.Count, Counted },
        { TerminalKind.Any, Anything },
        { TerminalKind.First, Front },
        { TerminalKind.FirstOrDefault, Front },
        { TerminalKind.Last, Back },
        { TerminalKind.LastOrDefault, Back },
        { TerminalKind.ElementAt, Placed },
        { TerminalKind.ElementAtOrDefault, Placed },
        { TerminalKind.Contains, Contained },
        { TerminalKind.ToList, Listed },
        { TerminalKind.ToArray, ConcatArray.Statements },
    };

    public static IEnumerable<CsStatement> Statements(ChainShape shape) => Answers[shape.Plan.Terminal.Kind](shape);

    private static IEnumerable<CsStatement> Counted(ChainShape shape)
    {
        CsStatement[] parts =
        [
            .. Sized(shape, Size, Wrapping.Root(shape), TextPart.Root(shape)),
            .. Sized(shape, More, Wrapping.Operand(shape), TextPart.Operand(shape)),
        ];
        return [.. parts, Cs.Return(Total())];
    }

    private static IEnumerable<CsStatement> Sized(
        ChainShape shape,
        string name,
        CsExpression source,
        CsExpression? text) =>
        text is null ? Count(shape, name, source) : [Cs.Var(name, TextPart.Length(text))];

    private static IEnumerable<CsStatement> Count(ChainShape shape, string name, CsExpression source)
    {
        var counted = Cs.Assign(Cs.Id(name), Wrapping.Linq(shape, "Count", source));
        yield return Cs.If(
            Cs.Unary(CsOperator.Not, Known(shape, source, name)),
            Cs.Body(Cs.Statement(counted)));
    }

    private static CsExpression Known(ChainShape shape, CsExpression source, string name) => Wrapping.Linq(
        shape, "TryGetNonEnumeratedCount", source, NodeFactory.Out(NodeFactory.Declaration(Cs.Type("int"), name)));

    private static CsExpression BothKnown(ChainShape shape) => Cs.Binary(
        CsOperator.AndAlso,
        Known(shape, Wrapping.Root(shape), Size),
        Known(shape, Wrapping.Operand(shape), More));

    private static CsExpression Total() =>
        NodeFactory.Checked(Cs.Binary(CsOperator.Add, Cs.Id(Size), Cs.Id(More)));

    private static IEnumerable<CsStatement> Anything(ChainShape shape)
    {
        var root = TextPart.Root(shape);
        if (root is null)
        {
            var some = Cs.Return(Cs.Binary(CsOperator.NotEqual, Total(), Cs.Literal(0)));
            yield return Cs.If(BothKnown(shape), Cs.Body(some));
        }

        yield return Cs.Block(Some(shape, Wrapping.Root(shape), root));
        yield return Cs.Block(Some(shape, Wrapping.Operand(shape), TextPart.Operand(shape)));
        yield return Cs.Return(Cs.Literal(false));
    }

    private static CsStatement Some(ChainShape shape, CsExpression source, CsExpression? text) => text is null
        ? Searched.First(shape, source, Found)
        : Cs.If(TextPart.Filled(text), Cs.Body(Cs.Return(Cs.Literal(true))));

    private static IEnumerable<CsStatement> Found(CsExpression value) =>
        [.. Searched.Discarded(value), Cs.Return(Cs.Literal(true))];

    private static IEnumerable<CsStatement> Front(ChainShape shape)
    {
        var text = TextPart.Root(shape);
        yield return text is null
            ? Searched.First(shape, Wrapping.Root(shape), value => [Cs.Return(value)])
            : Cs.If(TextPart.Filled(text), Cs.Body(Cs.Return(TextPart.Front(text))));
        yield return Cs.Return(
            Remaining(shape, Wrapping.Operand(shape), TextPart.Operand(shape), TextPart.Front));
    }

    private static IEnumerable<CsStatement> Back(ChainShape shape)
    {
        var text = TextPart.Operand(shape);
        yield return text is null
            ? Searched.Last(shape, Wrapping.Operand(shape), value => [Cs.Return(value)])
            : Cs.If(TextPart.Filled(text), Cs.Body(Cs.Return(TextPart.Back(text))));
        yield return Cs.Return(Remaining(shape, Wrapping.Root(shape), TextPart.Root(shape), TextPart.Back));
    }

    // Over an empty string only a terminal that raises still calls System.Linq, for its exception.
    private static CsExpression Remaining(
        ChainShape shape,
        CsExpression source,
        CsExpression? text,
        Func<CsExpression, CsExpression> read)
    {
        var method = shape.Plan.Terminal.Kind.ToString();
        var call = TerminalForms.Fallback(shape.Plan.Terminal) is { } given
            ? Wrapping.Linq(shape, method, source, Cs.Id(given.Name))
            : Wrapping.Linq(shape, method, source);
        if (text is null)
        {
            return call;
        }

        var none = TerminalForms.Result(shape.Plan.Terminal.Kind) == ResultForm.ElementOrDefault
            ? TerminalExit.Defaulted(shape)
            : call;
        return NodeFactory.Conditional(TextPart.Filled(text), read(text), none);
    }

    private static IEnumerable<CsStatement> Placed(ChainShape shape)
    {
        var index = Cs.Id(ElementAtTerminal.IndexName(shape));
        var positive = Cs.Binary(CsOperator.GreaterThanOrEqual, index, Cs.Literal(0));
        yield return Cs.If(
            positive,
            Cs.Body(
                Passed(shape, index, Size, Wrapping.Root(shape), TextPart.Root(shape)),
                Passed(shape, index, More, Wrapping.Operand(shape), TextPart.Operand(shape))));
        foreach (var statement in TerminalExit.MissingAnswer(shape))
        {
            yield return statement;
        }
    }

    private static CsStatement Passed(
        ChainShape shape,
        CsExpression index,
        string name,
        CsExpression source,
        CsExpression? text) => text is null
        ? Part(shape, index, name, source)
        : Cs.Block(
            Cs.If(
                Cs.Binary(CsOperator.LessThan, index, TextPart.Length(text)),
                Cs.Body(Cs.Return(NodeFactory.Index(text, index)))),
            Cs.Statement(
                Cs.Assign(index, Cs.Binary(CsOperator.Subtract, index, TextPart.Length(text)))));

    private static CsStatement Part(ChainShape shape, CsExpression index, string name, CsExpression source)
    {
        var size = Cs.Id(name);
        var inside = Cs.If(
            Cs.Binary(CsOperator.LessThan, index, size),
            Cs.Body(Cs.Return(Wrapping.Linq(shape, "ElementAt", source, index))));
        var passed = Cs.Statement(Cs.Assign(index, Cs.Binary(CsOperator.Subtract, index, size)));
        var enumerator = Cs.Id(FusedLoop.Enumerator);
        var hit = Cs.If(Cs.Binary(CsOperator.Equal, index, Cs.Literal(0)),
            Cs.Body(Cs.Return(enumerator.Member("Current"))));
        var scan = Cs.While(
            enumerator.Member("MoveNext").Call(), Cs.Body(hit, Cs.Statement(Cs.PostDecrement(index))));
        return Cs.If(
            Known(shape, source, name),
            Cs.Body(inside, passed),
            Cs.Block(Searched.Enumerating(shape, source, scan)));
    }

    private static IEnumerable<CsStatement> Contained(ChainShape shape)
    {
        var sought = NodeFactory.NullForgiving(Cs.Id(shape.Plan.Terminal.Arguments[0].Name));
        var first = In(shape, Wrapping.Root(shape), TextPart.Root(shape), sought);
        var second = In(shape, Wrapping.Operand(shape), TextPart.Operand(shape), sought);
        return [Cs.Return(Cs.Binary(CsOperator.OrElse, first, second))];
    }

    private static CsExpression In(
        ChainShape shape,
        CsExpression source,
        CsExpression? text,
        CsExpression sought) =>
        text is null ? Wrapping.Linq(shape, "Contains", source, sought) : TextPart.Contains(text, sought);

    private static IEnumerable<CsStatement> Listed(ChainShape shape)
    {
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var list = Cs.Id(shape.Accumulator);
        var created = NodeFactory.Conditional(
            BothKnown(shape), NodeFactory.New(type, Total()), NodeFactory.New(type));
        return
        [
            Cs.Local(type, shape.Accumulator, created),
            Cs.Statement(list.Member("AddRange").Call(Wrapping.Root(shape))),
            Cs.Statement(list.Member("AddRange").Call(Wrapping.Operand(shape))),
            Cs.Return(list),
        ];
    }
}
