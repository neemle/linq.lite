using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The reference's window is an Iterator<T> and an IList<T>: most terminals ask its count, indexer or ends.
internal static class WindowTerminal
{
    private const string Size = "size";
    public const string Count = "count";
    private const string Position = "position";

    private static readonly Dictionary<
        TerminalEmission,
        Func<ChainShape, TerminalExit, IEnumerable<CsStatement>>> Answers = new()
    {
        { TerminalEmission.WindowCount, Counted },
        { TerminalEmission.MappedWindowCount, MappedWindow.Count },
        { TerminalEmission.AnyCheapLength, Held },
        { TerminalEmission.FirstFound, First },
        { TerminalEmission.FirstOrDefaultFound, First },
        { TerminalEmission.LastAtEnd, Last },
        { TerminalEmission.LastOrDefaultAtEnd, Last },
        { TerminalEmission.ElementAtIndexed, At },
        { TerminalEmission.ElementAtOrDefaultIndexed, At },
        { TerminalEmission.WindowSingle, Single },
        { TerminalEmission.WindowSingleOrDefault, Single },
        { TerminalEmission.WindowLastMatch, LastMatch },
        { TerminalEmission.WindowLastOrDefaultMatch, LastMatch },
        { TerminalEmission.WindowToList, WindowCopy.ToList },
        { TerminalEmission.WindowToArray, WindowCopy.ToArray },
        { TerminalEmission.WindowContains, WindowCopy.Contains },
        { TerminalEmission.MappedWindowToList, MappedWindow.ToList },
        { TerminalEmission.MappedWindowToArray, MappedWindow.ToArray },
        { TerminalEmission.MappedWindowContains, MappedWindow.Contains },
    };

    public static IEnumerable<CsStatement> Statements(
        ChainShape shape,
        TerminalExit exit,
        Func<ChainShape, TerminalExit, IEnumerable<CsStatement>> looped) =>
        Answers.TryGetValue(shape.Emission!.Value, out var answer) ? answer(shape, exit) : looped(shape, exit);

    public static CsStatement[] Mapped(
        ChainShape shape,
        CsExpression index,
        bool discardLast,
        Func<CsExpression, IEnumerable<CsStatement>> use)
    {
        if (Enumerable.Range(0, shape.Stages).All(shape.Counted))
        {
            return [.. use(Element(index))];
        }

        var body = new List<CsStatement> { Cs.Var(FusedLoop.Item, Element(index)) };
        var value = FusedLoop.Between(shape, 0..shape.Stages, FusedLoop.Item, discardLast, body);
        return [.. body, .. use(Cs.Id(value))];
    }

    public static CsExpression Length(ChainShape shape) =>
        shape.Plan.Root == RootKind.Array ? Cs.Id(Kept(shape)).Member("Length")
        : shape.KeepsRoot ? NodeFactory.Cast(shape.Items, Cs.Id(DeadSkip.Root)).Member("Count")
        : Cs.Id(ChainShape.ItemsName).Member("Count");

    private static string Kept(ChainShape shape) => shape.KeepsRoot ? DeadSkip.Root : ChainShape.ItemsName;

    public static CsExpression LastIndex(CsExpression length) => Smaller(End(length), Cs.Id(WindowBounds.Max));

    public static IEnumerable<CsStatement> Counting(ChainShape shape)
    {
        var size = Cs.Id(Size);
        var min = Cs.Id(WindowBounds.Min);
        var held = Cs.Binary(
            CsOperator.Add, Cs.Binary(CsOperator.Subtract, LastIndex(size), min), Cs.Literal(1));
        var none = Cs.Binary(CsOperator.LessThanOrEqual, size, min);
        yield return Cs.Var(Size, Length(shape));
        yield return Cs.Var(Count, NodeFactory.Conditional(none, Cs.Literal(0), held));
    }

    public static CsExpression Element(CsExpression index) => NodeFactory.Index(Cs.Id(ChainShape.ItemsName), index);

    public static CsExpression Offset(CsExpression position) =>
        Cs.Binary(CsOperator.Add, Cs.Id(WindowBounds.Min), position);

    private static CsExpression End(CsExpression length) =>
        NodeFactory.Unchecked(Cs.Binary(CsOperator.Subtract, length, Cs.Literal(1)));

    private static CsExpression Smaller(CsExpression left, CsExpression right) =>
        NodeFactory.TypeReference(Cs.Type("global::System.Math")).Member("Min").Call(left, right);

    private static IEnumerable<CsStatement> Counted(ChainShape shape, TerminalExit exit) =>
        Counting(shape).Concat(exit.Answer(Cs.Id(Count)));

    private static IEnumerable<CsStatement> Held(ChainShape shape, TerminalExit exit) =>
        exit.Answer(Cs.Binary(CsOperator.GreaterThan, Length(shape), Cs.Id(WindowBounds.Min)));

    public static CsStatement Front(ChainShape shape, Func<CsExpression, IEnumerable<CsStatement>> answer)
    {
        var min = Cs.Id(WindowBounds.Min);
        return Cs.If(
            Cs.Binary(CsOperator.GreaterThan, Length(shape), min),
            Cs.Body(Mapped(shape, min, false, answer)));
    }

    private static IEnumerable<CsStatement> First(ChainShape shape, TerminalExit exit) =>
        exit.Missing.Prepend(Front(shape, exit.Answer));

    private static IEnumerable<CsStatement> Last(ChainShape shape, TerminalExit exit)
    {
        var size = Cs.Id(Size);
        yield return Cs.Var(Size, End(Length(shape)));
        yield return Cs.If(
            Cs.Binary(CsOperator.GreaterThanOrEqual, size, Cs.Id(WindowBounds.Min)),
            Cs.Body(Mapped(shape, Smaller(size, Cs.Id(WindowBounds.Max)), false, exit.Answer)));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> At(ChainShape shape, TerminalExit exit)
    {
        var index = Cs.Id(shape.Plan.Terminal.Arguments[0].Name);
        var read = shape.IsSelectWindow ? Stepped(shape, index, exit) : Listed(shape, index, exit);
        foreach (var statement in read.Concat(exit.Missing))
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Listed(ChainShape shape, CsExpression index, TerminalExit exit)
    {
        foreach (var statement in Counting(shape))
        {
            yield return statement;
        }

        var lenient = shape.Emission == TerminalEmission.ElementAtOrDefaultIndexed;
        CsStatement[] read =
            [.. lenient ? Recounted(shape, index) : [], .. exit.Answer(Element(Offset(index)))];
        yield return Cs.If(Within(index, Cs.Id(Count)), Cs.Body(read));
    }

    private static IEnumerable<CsStatement> Stepped(ChainShape shape, CsExpression index, TerminalExit exit)
    {
        var min = Cs.Id(WindowBounds.Min);
        var width = Cs.Binary(CsOperator.Subtract, Cs.Id(WindowBounds.Max), min);
        var inside = Cs.Binary(CsOperator.LessThanOrEqual, NodeFactory.Unsigned(index), NodeFactory.Unsigned(width));
        var left = NodeFactory.Unchecked(Cs.Binary(CsOperator.Subtract, Length(shape), min));
        var held = Cs.Binary(CsOperator.AndAlso, inside, Cs.Binary(CsOperator.LessThan, index, left));
        yield return Cs.If(held, Cs.Body(Mapped(shape, Offset(index), false, exit.Answer)));
    }

    private static IEnumerable<CsStatement> Single(ChainShape shape, TerminalExit exit)
    {
        foreach (var statement in Counting(shape))
        {
            yield return statement;
        }

        var count = Cs.Id(Count);
        yield return Cs.If(
            Cs.Binary(CsOperator.Equal, count, Cs.Literal(1)),
            Cs.Body([.. Recounted(shape, Cs.Literal(0)), .. exit.Answer(Element(Cs.Id(WindowBounds.Min)))]));
        yield return Cs.If(
            Cs.Binary(CsOperator.Equal, count, Cs.Literal(0)),
            Cs.Body([.. exit.Missing]));
        yield return Failures.Second(shape);
    }

    private static IEnumerable<CsStatement> LastMatch(ChainShape shape, TerminalExit exit)
    {
        foreach (var statement in Counting(shape))
        {
            yield return statement;
        }

        var position = Cs.Id(Position);
        List<CsStatement> body = shape.Plan.Root == RootKind.Array ? [] : [.. Indexed(shape, position)];
        body.Add(Cs.Var(FusedLoop.Item, Element(Offset(position))));
        var item = Cs.Id(FusedLoop.Item);
        var accepted = Cs.Id(shape.Plan.Terminal.Arguments[0].Name).Call(item);
        body.Add(Cs.If(accepted, Cs.Body([.. exit.Answer(item)])));
        var start = Cs.Binary(CsOperator.Subtract, Cs.Id(Count), Cs.Literal(1));
        var more = Cs.Binary(CsOperator.GreaterThanOrEqual, position, Cs.Literal(0));
        var step = new Values<CsExpression>([Cs.PostDecrement(position)]);
        yield return Cs.For(Cs.ForVar(Position, start), more, step, Cs.Body([.. body]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Recounted(ChainShape shape, CsExpression position) =>
        shape.Plan.Root switch
        {
            RootKind.List =>
                [Cs.If(WindowCopy.Exact(shape, CsOperator.NotEqual), Cs.Body([.. Indexed(shape, position)]))],
            RootKind.Listed => Indexed(shape, position),
            _ => [],
        };

    private static IEnumerable<CsStatement> Indexed(ChainShape shape, CsExpression position)
    {
        var size = Cs.Id("held");
        var min = Cs.Id(WindowBounds.Min);
        var width = Cs.Binary(CsOperator.Add, Cs.Binary(CsOperator.Subtract, LastIndex(size), min), Cs.Literal(1));
        var none = Cs.Binary(CsOperator.LessThanOrEqual, size, min);
        yield return Cs.Var("held", Length(shape));
        var within = Within(position, NodeFactory.Conditional(none, Cs.Literal(0), width));
        yield return Cs.If(Cs.Unary(CsOperator.Not, within), Cs.Body(OutOfRange()));
    }

    private static CsExpression Within(CsExpression index, CsExpression count) =>
        Cs.Binary(CsOperator.LessThan, NodeFactory.Unsigned(index), NodeFactory.Unsigned(count));

    private static CsStatement OutOfRange() =>
        Cs.Throw(NodeFactory.New(Cs.Type("ArgumentOutOfRangeException"), Cs.Literal("index")));
}
