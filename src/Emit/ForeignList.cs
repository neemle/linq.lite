using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A List<T> subclass may re-implement the members System.Linq reads a wrapped source through, so System.Linq builds
// and answers its Append or Prepend: the link takes no carrier, and the terminal receives the reference's object. Both
// tests stand in the interceptors, ahead of any carrier slot, so such a source costs little over the two calls.
internal static class ForeignList
{
    private const string Enumerable = "global::System.Linq.Enumerable";

    // A null source goes on to the shared link, which throws for it.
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

    // What the interceptor of the terminal calls for a source that is no carrier.
    public static CsExpression Terminal(ChainShape shape, CsExpression source) =>
        Linq(TerminalForms.Method(shape.Plan.Terminal.Kind)).Call(NodeFactory.NullForgiving(source));

    private static CsExpression Linq(string method) =>
        NodeFactory.TypeReference(Cs.Type(Enumerable)).Member(method);
}
