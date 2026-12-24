using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A List<T> subclass may re-implement what System.Linq reads, so its Append, Prepend and Concat stay System.Linq's.
internal static class ForeignList
{
    private const string Enumerable = "global::System.Linq.Enumerable";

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

        var passed = shape.IsSequence(stage)
            ? [NodeFactory.NullForgiving(source), NodeFactory.NullForgiving(other)]
            : new CsExpression[] { source, other };
        var call = Linq(shape.Plan.Stages[stage].Operator.ToString()).Call(passed);
        var foreign = tests.Aggregate((any, one) => Cs.Binary(CsOperator.OrElse, any, one));
        return Cs.If(foreign, Cs.Body(Cs.Return(call)));
    }

    public static CsExpression Terminal(ChainShape shape, CsExpression source) =>
        Linq(TerminalForms.Method(shape.Plan.Terminal.Kind)).Call(NodeFactory.NullForgiving(source));

    private static CsExpression Foreign(CsExpression value, CsType exact) => Cs.Binary(
        CsOperator.AndAlso,
        Cs.Binary(CsOperator.NotEqual, value, Cs.Literal(null)),
        Cs.Binary(CsOperator.NotEqual, value.Member("GetType").Call(), NodeFactory.TypeOf(exact)));

    private static CsExpression Linq(string method) =>
        NodeFactory.TypeReference(Cs.Type(Enumerable)).Member(method);
}
