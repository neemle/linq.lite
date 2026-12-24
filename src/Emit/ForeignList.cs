using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A List<T> subclass may re-implement what System.Linq reads, so its Append and Prepend stay System.Linq's.
internal static class ForeignList
{
    private const string Enumerable = "global::System.Linq.Enumerable";

    public static CsStatement Link(ChainShape shape, int stage, string argument)
    {
        var source = Cs.Id("source");
        var other = Cs.Binary(
            CsOperator.NotEqual, source.Member("GetType").Call(), NodeFactory.TypeOf(shape.Root));
        var foreign = Cs.Binary(
            CsOperator.AndAlso, Cs.Binary(CsOperator.NotEqual, source, Cs.Literal(null)), other);
        var call = Linq(shape.Plan.Stages[stage].Operator.ToString()).Call(source, Cs.Id(argument));
        return Cs.If(foreign, Cs.Body(Cs.Return(call)));
    }

    public static CsExpression Terminal(ChainShape shape, CsExpression source) =>
        Linq(TerminalForms.Method(shape.Plan.Terminal.Kind)).Call(NodeFactory.NullForgiving(source));

    private static CsExpression Linq(string method) =>
        NodeFactory.TypeReference(Cs.Type(Enumerable)).Member(method);
}
