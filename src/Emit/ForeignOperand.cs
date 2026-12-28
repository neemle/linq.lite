using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Concat with an operand of any other type: System.Linq's own calls on it, in its order, without its iterator.
internal static class ForeignOperand
{
    private const string Size = "size";
    private const string More = "more";
    private const string None = "none";
    private const string Rooted = "rooted";

    public static int? Link(ChainShape shape) => Enumerable.Range(0, shape.Plan.Stages.Length)
        .Where(stage => shape.Plan.Stages[stage].OperandRoot == RootKind.Collection)
        .Select(stage => (int?)stage)
        .FirstOrDefault();

    public static CsExpression Empty(ChainShape shape, CsExpression operand, string name = None)
    {
        var array = TypeSpelling.Leading(TypeSpelling.ArrayOf(TypeText.ErasedType(shape.ElementText(0))));
        return Cs.Binary(
            CsOperator.AndAlso,
            NodeFactory.Is(operand, Cs.DeclarationPattern(array, name)),
            Cs.Binary(CsOperator.Equal, Cs.Id(name).Member("Length"), Cs.Literal(0)));
    }

    public static IEnumerable<CsStatement> Count(ChainShape shape, int link, TerminalExit exit)
    {
        var operand = Cs.Id(shape.Local(link));
        var counted = Cs.Assign(Cs.Id(More), ForeignList.Linq("Count").Call(operand));
        if (shape.Plan.Stages[link].OperandShape == OperandShape.Text)
        {
            var text = NodeFactory.Cast(Cs.Type("string"), operand);
            var length = NodeFactory.Int(More, text.Member("Length"));
            return [NodeFactory.Int(Size, Length(shape)), length, .. exit.Answer(Total())];
        }

        return
        [
            NodeFactory.Int(Size, Length(shape)),
            Cs.If(Cs.Unary(CsOperator.Not, Known(operand)), Cs.Body(Cs.Statement(counted))),
            .. exit.Answer(Total()),
        ];
    }

    public static IEnumerable<CsStatement> ToList(ChainShape shape, int link, TerminalExit exit)
    {
        var operand = Cs.Id(shape.Local(link));
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var list = Cs.Id(shape.Accumulator);
        var created = NodeFactory.Conditional(Known(operand), NodeFactory.New(type, Total()), NodeFactory.New(type));
        var items = Cs.Id(ChainShape.ItemsName);
        var first = shape.OverGenerated
            ? OperandBuilder.Copied(items, Rooted, list)
            : Cs.Statement(list.Member("AddRange").Call(items));
        return
        [
            NodeFactory.Int(Size, Length(shape)),
            Cs.Local(type, shape.Accumulator, created),
            first,
            Cs.Statement(list.Member("AddRange").Call(operand)),
            .. exit.Answer(list),
        ];
    }

    private static CsExpression Known(CsExpression operand) => ForeignList.Linq("TryGetNonEnumeratedCount")
        .Call(operand, NodeFactory.Out(NodeFactory.Declaration(Cs.Type("int"), More)));

    private static CsExpression Total() =>
        NodeFactory.Checked(Cs.Binary(CsOperator.Add, Cs.Id(Size), Cs.Id(More)));

    private static CsExpression Length(ChainShape shape) => Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember);
}
