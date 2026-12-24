using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// System.Linq reads a List<T> subclass or an empty array operand of Concat otherwise: such a Concat leaves here.
internal static class ForeignList
{
    private const string Enumerable = "global::System.Linq.Enumerable";

    public static CsStatement Link(ChainShape shape, int stage, string argument)
    {
        var source = Cs.Id(shape.SourceName(stage));
        var other = Cs.Id(argument);
        var tests = new List<CsExpression>();
        if (shape.Plan.Stages[stage].OperandRoot == RootKind.List)
        {
            tests.Add(Foreign(other, shape.Delegate(stage)));
        }

        if (shape.IsSequence(stage))
        {
            tests.AddRange(EmptyOperands(shape, stage, source, other));
        }

        var handed = Linq(shape.Plan.Stages[stage].Operator.ToString())
            .Call(NodeFactory.NullForgiving(source), NodeFactory.NullForgiving(other));
        var foreign = tests.Aggregate((any, one) => Cs.Binary(CsOperator.OrElse, any, one));
        return Cs.If(foreign, Cs.Body(Cs.Return(handed)));
    }

    private static IEnumerable<CsExpression> EmptyOperands(
        ChainShape shape,
        int stage,
        CsExpression first,
        CsExpression second)
    {
        if (shape.Plan.Root == RootKind.Array)
        {
            yield return Empty(first, shape.Root);
        }
        else if (shape.Plan.Collection is { IsOpen: true })
        {
            yield return ForeignOperand.Empty(shape, first, "bare");
        }

        if (shape.Plan.Stages[stage].OperandRoot == RootKind.Array)
        {
            yield return Empty(second, shape.Delegate(stage));
        }
        else if (shape.Plan.Stages[stage].OperandRoot == RootKind.Collection)
        {
            yield return ForeignOperand.Empty(shape, second);
        }
    }

    public static CsStatement IndexedFirst(ChainShape shape)
    {
        var type = Cs.Id(shape.SourceName(0)).Member("GetType").Call();
        var foreign = Cs.Binary(CsOperator.NotEqual, type, NodeFactory.TypeOf(shape.Root));
        return Cs.If(foreign, Cs.Body(StandDown.Returned(shape, 0)));
    }

    public static CsStatement[] Carried(CsType carrier, string name, CsStatement otherwise) =>
    [
        Cs.Local(Cs.Nullable(carrier), name, NodeFactory.As(carrier, Cs.Id("source"))),
        Cs.If(Cs.Binary(CsOperator.Equal, Cs.Id(name), Cs.Literal(null)), Cs.Body(otherwise)),
    ];

    public static CsExpression Terminal(ChainShape shape, CsExpression source)
    {
        var arguments = shape.Plan.Terminal.Arguments.Select(argument => Cs.Id(argument.Name));
        return Linq(TerminalForms.Method(shape.Plan.Terminal.Kind))
            .Call([NodeFactory.NullForgiving(source), .. arguments]);
    }

    public static CsExpression Linq(string method) =>
        NodeFactory.TypeReference(Cs.Type(Enumerable)).Member(method);

    private static CsExpression Empty(CsExpression value, CsType array) => Cs.Binary(
        CsOperator.AndAlso,
        Cs.Binary(CsOperator.NotEqual, value, Cs.Literal(null)),
        Cs.Binary(CsOperator.Equal, NodeFactory.Cast(array, value).Member("Length"), Cs.Literal(0)));

    private static CsExpression Foreign(CsExpression value, CsType exact) => Cs.Binary(
        CsOperator.AndAlso,
        Cs.Binary(CsOperator.NotEqual, value, Cs.Literal(null)),
        Cs.Binary(CsOperator.NotEqual, value.Member("GetType").Call(), NodeFactory.TypeOf(exact)));
}
