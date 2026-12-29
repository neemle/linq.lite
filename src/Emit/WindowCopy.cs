using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A span copy over exactly T[] or List<T>, else reads; compact asks Count again; past the end, the version.
internal static class WindowCopy
{
    private const string Count = "count";
    private const string Part = "slice";
    private const string Position = "position";
    private const string Span = "span";
    private const string Value = "value";
    private const string Asked = "asked";
    private const string Again = "again";
    private const string Room = "room";
    private const int GuardedCopyMajor = 11;

    public static bool Wrapped(ChainShape shape, Segment segment) =>
        segment.Link is null && shape.State is { IsWrapper: true, Source.Kind: UnitKind.IListSkipTake };

    public static IEnumerable<CsStatement> IntoArray(ChainShape shape, CsExpression array, CsExpression at)
    {
        var span = SpanOf(shape);
        CsStatement[] copied =
        [
            Cs.Local(span, Part, NodeFactory.New(span, array, at, Cs.Id(Count))),
            .. Into(shape, Cs.Id(Part)),
        ];
        var skips = shape.State!.Kind == UnitKind.ConcatN || shape.Plan.Terminal.LinqMajor >= GuardedCopyMajor;
        return skips ? [Some(copied)] : [SomeOrOlder(copied)];
    }

    public static CsStatement IntoList(ChainShape shape, CsExpression list, int before)
    {
        var count = Cs.Id(Count);
        var span = ToListNames.Marshal("AsSpan").Call(list);
        var held = before == 0 ? count : Arithmetic.Sum(count, Cs.Literal(before));
        var type = ToListNames.SpanOver(TypeText.Parse(shape.Plan.Terminal.ResultType));
        return Some(
        [
            Cs.Statement(ToListNames.Marshal("SetCount").Call(list, held)),
            Cs.Local(type, Part, before == 0 ? span : span.Member("Slice").Call(Cs.Literal(before))),
            .. Into(shape, Cs.Id(Part)),
        ]);
    }

    private static CsStatement Some(CsStatement[] body) => Cs.If(Any(), Cs.Body(body));

    private static CsStatement SomeOrOlder(CsStatement[] body)
    {
        var past = Cs.Binary(CsOperator.LessThan, Cs.Id(WindowTerminal.Size), Cs.Id(WindowBounds.Min));
        var older = Cs.Binary(CsOperator.LessThan, ForeignList.RunningMajor, Cs.Literal(GuardedCopyMajor));
        var thrown = Cs.Binary(CsOperator.AndAlso, past, older);
        return Cs.If(Cs.Binary(CsOperator.OrElse, Any(), thrown), Cs.Body(body));
    }

    private static CsExpression Any() => Cs.Binary(CsOperator.NotEqual, Cs.Id(Count), Cs.Literal(0));

    public static IEnumerable<CsStatement> ToArray(ChainShape shape, TerminalExit exit)
    {
        foreach (var statement in WindowTerminal.Counting(shape))
        {
            yield return statement;
        }

        var element = shape.Element(shape.TerminalIndex);
        var array = Cs.Id(shape.Accumulator);
        var empty = EmptyArray.Result(shape, shape.TerminalIndex - 1);
        yield return Cs.If(Cs.Binary(CsOperator.Equal, Cs.Id(Count), Cs.Literal(0)), Cs.Body([.. exit.Answer(empty)]));
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        yield return Cs.Local(type, shape.Accumulator, NodeFactory.NewArray(element, Cs.Id(Count)));
        var whole = NodeFactory.New(SpanOf(shape), array, Cs.Literal(0), Cs.Id(Again));
        foreach (var statement in Filled(shape, array, whole))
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
        var count = Cs.Id(Count);
        yield return Cs.Local(type, shape.Accumulator, Made(shape, type, count));
        CsStatement[] filled =
        [
            Cs.Statement(ToListNames.Marshal("SetCount").Call(list, count)),
            Cs.Local(ToListNames.SpanOver(type), Span, ToListNames.Marshal("AsSpan").Call(list)),
            .. Filled(shape, Cs.Id(Span), Cs.Id(Span).Member("Slice").Call(Cs.Literal(0), Cs.Id(Again))),
        ];
        yield return Cs.If(Cs.Binary(CsOperator.NotEqual, count, Cs.Literal(0)), Cs.Body(filled));
        foreach (var statement in exit.Answer(list))
        {
            yield return statement;
        }
    }

    private static CsExpression Made(ChainShape shape, CsType type, CsExpression count) =>
        shape.Compact ? NodeFactory.New(type, count)
        : shape.SizeOptimised.SizesItsList
            ? NodeFactory.New(type, NodeFactory.Conditional(StandDown.On, count, Cs.Literal(0)))
        : NodeFactory.New(type);

    public static IEnumerable<CsStatement> Contains(ChainShape shape, TerminalExit exit)
    {
        foreach (var statement in WindowTerminal.Counting(shape))
        {
            yield return statement;
        }

        var argument = shape.Plan.Terminal.Arguments[0];
        var element = shape.Element(0);
        var search = NodeFactory.Generic("global::System.MemoryExtensions", "IndexOf", element);
        var named = argument.TypeText != shape.ElementText(0) || argument.TypeText.TrimEnd('?').EndsWith(']');
        var value = named ? NodeFactory.Cast(element, Cs.Id(argument.Name)) : Cs.Id(argument.Name);
        var found = search.Call(Slice(shape), value, Cs.Literal(null));
        var held = Cs.Binary(CsOperator.GreaterThanOrEqual, found, Cs.Literal(0));
        if (shape.KeepsRoot)
        {
            var some = Cs.Binary(CsOperator.NotEqual, Cs.Id(Count), Cs.Literal(0));
            var tested = Cs.If(held, Cs.Body([.. exit.Answer(Cs.Literal(true))]));
            var chosen = Cs.If(Exact(shape), Cs.Body(tested), Cs.Block([Each(argument, exit)]));
            yield return Cs.If(some, Cs.Body(chosen));
            yield break;
        }

        yield return Cs.If(
            Cs.Binary(CsOperator.Equal, Cs.Id(Count), Cs.Literal(0)),
            Cs.Body([.. exit.Answer(Cs.Literal(false))]));
        if (shape.Plan.Root != RootKind.Listed)
        {
            yield return Cs.If(Exact(shape), Cs.Body([.. exit.Answer(held)]));
        }

        yield return Each(argument, exit);
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    private static CsStatement Each(TerminalArgument argument, TerminalExit exit)
    {
        var element = WindowTerminal.Element(WindowTerminal.Offset(Cs.Id(Position)));
        var equal = TerminalTest.Comparison(argument, element, Cs.Id(argument.Name));
        return Loop([Cs.If(equal, Cs.Body([.. exit.Answer(Cs.Literal(true))]))]);
    }

    private static IEnumerable<CsStatement> Into(ChainShape shape, CsExpression destination)
    {
        var at = WindowTerminal.Offset(Cs.Id(Position));
        var read = Cs.Assign(NodeFactory.Index(destination, Cs.Id(Position)), WindowTerminal.Element(at));
        var loop = Loop([Cs.Statement(read)]);
        if (shape.Plan.Root == RootKind.Listed)
        {
            yield return loop;
            yield break;
        }

        var copied = Slice(shape).Member("CopyTo").Call(destination);
        yield return Cs.If(Exact(shape), Cs.Body(Cs.Statement(copied)), Cs.Block(loop));
    }

    private static IEnumerable<CsStatement> Filled(ChainShape shape, CsExpression whole, CsExpression sliced)
    {
        if (!WindowTerminal.AsksAgain(shape))
        {
            return Into(shape, whole);
        }

        var at = WindowTerminal.Offset(Cs.Id(Position));
        var read = Cs.Assign(NodeFactory.Index(Cs.Id(Room), Cs.Id(Position)), WindowTerminal.Element(at));
        return
        [
            .. WindowTerminal.Counting(shape, Asked, Again),
            Cs.Local(SpanOf(shape), Room, sliced),
            Loop([Cs.Statement(read)], Again),
        ];
    }

    private static CsType SpanOf(ChainShape shape) =>
        Cs.Generic("global::System.Span", shape.Element(shape.TerminalIndex));

    private static CsStatement Loop(CsStatement[] body, string bound = Count)
    {
        var position = Cs.Id(Position);
        var more = Cs.Binary(CsOperator.LessThan, position, Cs.Id(bound));
        var step = new Values<CsExpression>([Arithmetic.Next(position)]);
        return Cs.For(NodeFactory.Counter(Position, Cs.Literal(0)), more, step, Cs.Body(body));
    }

    public static CsExpression Exact(ChainShape shape, CsOperator comparison = CsOperator.Equal) => Cs.Binary(
        comparison,
        Cs.Id(ChainShape.ItemsName).Member("GetType").Call(),
        NodeFactory.TypeOf(shape.Root));

    private static CsExpression Slice(ChainShape shape)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var min = Cs.Id(WindowBounds.Min);
        var count = Cs.Id(Count);
        if (shape.Plan.Root == RootKind.Array)
        {
            var span = Cs.Generic("global::System.ReadOnlySpan", shape.Element(0));
            return NodeFactory.New(span, items, min, count);
        }

        return ToListNames.Marshal("AsSpan").Call(NodeFactory.Cast(shape.Root, items)).Member("Slice")
            .Call(min, count);
    }
}
