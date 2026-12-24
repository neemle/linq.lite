using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The answers a generated root gives from its bounds, without a loop that counts.
internal static class RootTerminal
{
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

    private static CsExpression Element(CsExpression index) =>
        NodeFactory.Index(Cs.Id(ChainShape.ItemsName), index);

    private static CsExpression Length(ChainShape shape) => Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember);
}
