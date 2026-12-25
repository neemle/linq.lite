using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The terminals an AppendPrepend1Iterator answers itself, by the calls it makes on its source and its item.
internal static class ItemCalls
{
    private const string Held = "held";
    private const string Size = "size";
    private const string At = "at";
    private const string Current = "current";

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
        { TerminalKind.ToList, ItemList.Statements },
        { TerminalKind.ToArray, ItemArray.Statements },
    };

    public static IEnumerable<CsStatement> Statements(ChainShape shape) => Answers[shape.Plan.Terminal.Kind](shape);

    private static IEnumerable<CsStatement> Counted(ChainShape shape)
    {
        var count = TextPart.Root(shape) is { } text
            ? TextPart.Length(text)
            : Wrapping.Linq(shape, "Count", Wrapping.Root(shape));
        return [Cs.Return(Wrapping.One(shape, count))];
    }

    private static IEnumerable<CsStatement> Anything(ChainShape shape)
    {
        if (!Wrapping.Sized(shape.Plan))
        {
            var held = Cs.Id(Held);
            var count = Wrapping.One(shape, held.Member("Count"));
            var test = NodeFactory.Is(
                Wrapping.Root(shape), Cs.DeclarationPattern(Wrapping.Of("ICollection", shape), Held));
            yield return Cs.If(test, Cs.Body(Cs.Return(Cs.Binary(CsOperator.NotEqual, count, Cs.Literal(0)))));
        }

        if (Wrapping.Appends(shape) && !Wrapping.Sized(shape.Plan) && !Wrapping.Collected(shape.Plan))
        {
            yield return Searched.First(shape, Wrapping.Root(shape), Searched.Discarded);
        }

        yield return Cs.Return(Cs.Literal(true));
    }

    private static IEnumerable<CsStatement> Front(ChainShape shape) => Wrapping.Appends(shape)
        ? [Cs.Return(OrItem(shape, "FirstOrDefault", TextPart.Front))]
        : [Cs.Return(Wrapping.Other(shape))];

    private static IEnumerable<CsStatement> Back(ChainShape shape) => Wrapping.Appends(shape)
        ? [Cs.Return(Wrapping.Other(shape))]
        : [Cs.Return(OrItem(shape, "LastOrDefault", TextPart.Back))];

    // The source's own element at that end, or the item when the source has none.
    private static CsExpression OrItem(ChainShape shape, string method, Func<CsExpression, CsExpression> read)
    {
        var other = Wrapping.Other(shape);
        return TextPart.Root(shape) is { } text
            ? NodeFactory.Conditional(TextPart.Filled(text), read(text), other)
            : Wrapping.Linq(shape, method, Wrapping.Root(shape), other);
    }

    private static IEnumerable<CsStatement> Contained(ChainShape shape)
    {
        var argument = shape.Plan.Terminal.Arguments[0];
        var sought = Cs.Id(argument.Name);
        var item = TerminalTest.Comparison(argument, Wrapping.Other(shape), sought);
        var rest = TextPart.Root(shape) is { } text
            ? TextPart.Contains(text, sought)
            : Wrapping.Linq(shape, "Contains", Wrapping.Root(shape), NodeFactory.NullForgiving(sought));
        return [Cs.Return(Cs.Binary(CsOperator.OrElse, item, rest))];
    }

    private static IEnumerable<CsStatement> Placed(ChainShape shape) =>
        Wrapping.Appends(shape) ? AfterTheSource(shape) : BeforeTheSource(shape);

    private static IEnumerable<CsStatement> BeforeTheSource(ChainShape shape)
    {
        var index = Cs.Id(ElementAtTerminal.IndexName(shape));
        yield return Cs.If(
            Cs.Binary(CsOperator.Equal, index, Cs.Literal(0)),
            Cs.Body(Cs.Return(Wrapping.Other(shape))));
        var less = NodeFactory.Unchecked(Cs.Binary(CsOperator.Subtract, index, Cs.Literal(1)));
        if (TextPart.Root(shape) is { } text)
        {
            var at = Cs.Id(At);
            yield return Cs.Var(At, less);
            yield return ReturnedWithin(text, at);
            foreach (var statement in TerminalExit.MissingAnswer(shape))
            {
                yield return statement;
            }

            yield break;
        }

        if (shape.Plan.Terminal.Kind == TerminalKind.ElementAtOrDefault)
        {
            yield return Cs.Return(Wrapping.Linq(shape, "ElementAtOrDefault", Wrapping.Root(shape), less));
            yield break;
        }

        yield return Cs.Var(At, less);
        yield return Unbroken(shape, Cs.Id(At));
        foreach (var statement in TerminalExit.MissingAnswer(shape))
        {
            yield return statement;
        }
    }

    private static CsStatement Unbroken(ChainShape shape, CsExpression at)
    {
        var listed = Cs.Id("listed");
        var inside = Cs.Binary(
            CsOperator.LessThan, NodeFactory.Unsigned(at), NodeFactory.Unsigned(listed.Member("Count")));
        var front = Cs.If(inside, Cs.Body(Cs.Return(NodeFactory.Index(listed, at))));
        var enumerator = Cs.Id(FusedLoop.Enumerator);
        var hit = Cs.If(Cs.Binary(CsOperator.Equal, at, Cs.Literal(0)),
            Cs.Body(Cs.Return(enumerator.Member("Current"))));
        var scan = Cs.While(
            enumerator.Member("MoveNext").Call(), Cs.Body(hit, Cs.Statement(Cs.PostDecrement(at))));
        var walked = Cs.If(
            Cs.Binary(CsOperator.GreaterThanOrEqual, at, Cs.Literal(0)),
            Cs.Body(Searched.Enumerating(shape, Wrapping.Root(shape), scan)));
        return Cs.If(Searched.IsListed(shape, Wrapping.Root(shape)), Cs.Body(front), walked);
    }

    private static CsStatement ReturnedWithin(CsExpression text, CsExpression at) =>
        Cs.If(TextPart.Holds(text, at), Cs.Body(Cs.Return(NodeFactory.Index(text, at))));

    private static IEnumerable<CsStatement> AfterTheSource(ChainShape shape)
    {
        var index = Cs.Id(ElementAtTerminal.IndexName(shape));
        var walked = TextPart.Root(shape) is { } text
            ? Read(shape, text, index)
            : Scanned(shape, index);
        foreach (var statement in walked)
        {
            yield return statement;
        }

        foreach (var statement in TerminalExit.MissingAnswer(shape))
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Read(ChainShape shape, CsExpression text, CsExpression index)
    {
        yield return ReturnedWithin(text, index);
        yield return Cs.If(
            Cs.Binary(CsOperator.Equal, index, TextPart.Length(text)),
            Cs.Body(Cs.Return(Wrapping.Other(shape))));
    }

    private static IEnumerable<CsStatement> Scanned(ChainShape shape, CsExpression index)
    {
        var other = Wrapping.Other(shape);
        yield return Cs.If(
            Cs.Binary(CsOperator.Equal, index, Cs.Literal(0)),
            Cs.Body(Cs.Return(Wrapping.Linq(shape, "FirstOrDefault", Wrapping.Root(shape), other))));
        var current = Cs.Id(Current);
        var hit = Cs.If(Cs.Binary(CsOperator.Equal, index, Cs.Literal(0)), Cs.Body(Cs.Return(current)));
        var enumerator = Cs.Id(FusedLoop.Enumerator);
        var read = Cs.Var(Current, enumerator.Member("Current"));
        var scan = Cs.While(
            enumerator.Member("MoveNext").Call(),
            Cs.Body(read, hit, Cs.Statement(Cs.PostDecrement(index))));
        yield return Cs.If(
            Cs.Binary(CsOperator.GreaterThan, index, Cs.Literal(0)),
            Cs.Body(
                Searched.Enumerating(shape, Wrapping.Root(shape), scan),
                Cs.If(Cs.Binary(CsOperator.Equal, index, Cs.Literal(0)), Cs.Body(Cs.Return(other)))));
    }
}
