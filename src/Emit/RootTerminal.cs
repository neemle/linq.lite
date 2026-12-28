using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The answers a generated root gives from its bounds, without a loop that counts.
internal static class RootTerminal
{
    private const string Index = "index";

    public static IEnumerable<CsStatement> Count(ChainShape shape, TerminalExit exit) => exit.Answer(Length(shape));

    public static IEnumerable<CsStatement> MappedCount(ChainShape shape, TerminalExit exit)
    {
        var body = new List<CsStatement>();
        FusedLoop.Stages(shape, true, body);
        return [.. FusedLoop.Over(shape, body), .. exit.Answer(Length(shape))];
    }

    public static IEnumerable<CsStatement> RepeatToList(ChainShape shape, TerminalExit exit)
    {
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var list = Cs.Id(shape.Accumulator);
        var filled = ToListNames.Marshal("AsSpan").Call(list).Member("Fill").Call(Element(Cs.Literal(0)));
        return
        [
            Cs.Local(type, shape.Accumulator, NodeFactory.New(type, Length(shape))),
            Cs.Statement(ToListNames.Marshal("SetCount").Call(list, Length(shape))),
            Cs.Statement(filled),
            .. exit.Answer(list),
        ];
    }

    public static IEnumerable<CsStatement> Single(ChainShape shape, TerminalExit exit) =>
    [
        Cs.If(
            Cs.Binary(CsOperator.Equal, Length(shape), Cs.Literal(1)),
            Cs.Body([.. exit.Answer(Element(Cs.Literal(0)))])),
        .. exit.Second,
    ];

    public static IEnumerable<CsStatement> LastMatch(ChainShape shape, TerminalExit exit)
    {
        var index = Cs.Id(Index);
        var item = Cs.Id(FusedLoop.Item);
        var accepted = Cs.Id(shape.Plan.Terminal.Arguments[0].Name).Call(item);
        var start = Arithmetic.Difference(Length(shape), Cs.Literal(1));
        var more = Cs.Binary(CsOperator.GreaterThanOrEqual, index, Cs.Literal(0));
        var step = new Values<CsExpression>([Arithmetic.Previous(index)]);
        var body = Cs.Body(
            Cs.Local(shape.Element(0), FusedLoop.Item, Element(index)),
            Cs.If(accepted, Cs.Body([.. exit.Answer(item)])));
        return [Cs.For(NodeFactory.Counter(Index, start), more, step, body), .. exit.Missing];
    }

    public static IEnumerable<CsStatement> RangeToArray(ChainShape shape, TerminalExit exit)
    {
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var array = Cs.Id(shape.Accumulator);
        return
        [
            Cs.Local(type, shape.Accumulator, NodeFactory.NewArray(Cs.Int, Length(shape))),
            Filled(array),
            .. exit.Answer(array),
        ];
    }

    public static IEnumerable<CsStatement> RangeToList(ChainShape shape, TerminalExit exit)
    {
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var list = Cs.Id(shape.Accumulator);
        return
        [
            Cs.Local(type, shape.Accumulator, NodeFactory.New(type, Length(shape))),
            Cs.Statement(ToListNames.Marshal("SetCount").Call(list, Length(shape))),
            Filled(ToListNames.Marshal("AsSpan").Call(list)),
            .. exit.Answer(list),
        ];
    }

    public static IEnumerable<CsStatement> RepeatToArray(ChainShape shape, TerminalExit exit) =>
        exit.Answer(Cs.Id(ChainShape.ItemsName).Member(RepeatItems.ToArray).Call());

    public static IEnumerable<CsStatement> Extreme(ChainShape shape, TerminalExit exit) => exit.Answer(Element(
        shape.Plan.Terminal.Kind == TerminalKind.Min
            ? Cs.Literal(0)
            : Arithmetic.Difference(Length(shape), Cs.Literal(1))));

    public static IEnumerable<CsStatement> RangeContains(ChainShape shape, TerminalExit exit) => exit.Answer(
        Cs.Id(ChainShape.ItemsName).Member(RangeItems.Contains).Call(Cs.Id(shape.Plan.Terminal.Arguments[0].Name)));

    public static IEnumerable<CsStatement> RepeatContains(ChainShape shape, TerminalExit exit)
    {
        var argument = shape.Plan.Terminal.Arguments[0];
        return exit.Answer(TerminalTest.Comparison(argument, Element(Cs.Literal(0)), Cs.Id(argument.Name)));
    }

    private static CsStatement Filled(CsExpression destination) => Cs.Statement(
        Cs.Id(RangeItems.Name).Member(RangeFill.Name).Call(destination, Element(Cs.Literal(0))));

    private static CsExpression Element(CsExpression index) =>
        NodeFactory.Index(Cs.Id(ChainShape.ItemsName), index);

    private static CsExpression Length(ChainShape shape) => Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember);
}
