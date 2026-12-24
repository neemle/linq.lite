using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// System.Linq reads a List<T> subclass or an empty array operand of Concat otherwise: such a chain leaves here.
internal static class ForeignList
{
    private const string Enumerable = "global::System.Linq.Enumerable";

    private const string Collection = "global::System.Collections.Generic.ICollection";

    private const string Counted = "count";

    private const int CheckedCountMajor = 11;

    public static CsStatement Link(ChainShape shape, int stage, string argument)
    {
        var source = Cs.Id(shape.SourceName(stage));
        var other = Cs.Id(argument);
        var tests = new List<CsExpression>();
        if (shape.Plan.Root == RootKind.List)
        {
            tests.Add(Foreign(source, shape.Root));
        }

        if (shape.Plan.Stages[stage].OperandRoot == RootKind.List)
        {
            tests.Add(Foreign(other, shape.Delegate(stage)));
        }

        if (shape.IsSequence(stage))
        {
            tests.AddRange(EmptyOperands(shape, stage, source, other));
        }

        var passed = shape.IsSequence(stage)
            ? [NodeFactory.NullForgiving(source), NodeFactory.NullForgiving(other)]
            : new CsExpression[] { source, other };
        var handed = Counts(shape) ? source : Linq(shape.Plan.Stages[stage].Operator.ToString()).Call(passed);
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

        if (shape.Plan.Stages[stage].OperandRoot == RootKind.Array)
        {
            yield return Empty(second, shape.Delegate(stage));
        }
    }

    public static CsStatement IndexedFirst(ChainShape shape)
    {
        var type = Cs.Id(shape.SourceName(0)).Member("GetType").Call();
        var foreign = Cs.Binary(CsOperator.NotEqual, type, NodeFactory.TypeOf(shape.Root));
        return Cs.If(foreign, Cs.Body(StandDown.Returned(shape, 0)));
    }

    public static CsStatement[] Carried(
        CsExpression source,
        CsType carrier,
        string name,
        params CsStatement[] otherwise) =>
    [
        Cs.Local(Cs.Nullable(carrier), name, NodeFactory.As(carrier, source)),
        Cs.If(Cs.Binary(CsOperator.Equal, Cs.Id(name), Cs.Literal(null)), Cs.Body(otherwise)),
    ];

    public static CsStatement[] Terminal(ChainShape shape, CsExpression source)
    {
        var held = NodeFactory.NullForgiving(source);
        return Counts(shape)
            ? OneMore(shape, held)
            : [Cs.Return(Linq(TerminalForms.Method(shape.Plan.Terminal.Kind)).Call(held))];
    }

    private static CsStatement[] OneMore(ChainShape shape, CsExpression held)
    {
        var element = TypeText.Parse(shape.SignatureText(shape.TerminalIndex));
        var count = Cs.Id(Counted);
        var sum = Cs.Binary(CsOperator.Add, count, Cs.Literal(1));
        var wrapped = NodeFactory.Conditional(Wraps(count), NodeFactory.Unchecked(sum), NodeFactory.Checked(sum));
        return
        [
            Cs.Var(Counted, NodeFactory.Cast(Cs.Generic(Collection, element), held).Member("Count")),
            Cs.Return(shape.Plan.Terminal.LinqMajor >= CheckedCountMajor ? NodeFactory.Checked(sum) : wrapped),
        ];
    }

    private static CsExpression Wraps(CsExpression count)
    {
        var major = NodeFactory.TypeReference(Cs.Type("global::System.Environment")).Member("Version").Member("Major");
        return Cs.Binary(
            CsOperator.OrElse,
            Cs.Binary(CsOperator.NotEqual, count, Cs.Literal(int.MaxValue)),
            Cs.Binary(CsOperator.LessThan, major, Cs.Literal(CheckedCountMajor)));
    }

    private static bool Counts(ChainShape shape) => shape.Emission == TerminalEmission.WrappedCount
        && shape.Plan.Stages.All(stage => stage.ArgumentKind != ArgumentKind.Sequence);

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
