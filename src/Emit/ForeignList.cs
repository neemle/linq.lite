using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A List<T> subclass may re-implement the members System.Linq reads a wrapped source through, so System.Linq builds
// and answers its Append or Prepend: the link takes no carrier, and the terminal receives the reference's object.
internal static class ForeignList
{
    private const string Enumerable = "global::System.Linq.Enumerable";

    public static CsStatement Link(ChainShape shape, int stage, string argument)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var exact = NodeFactory.TypeOf(shape.Root);
        var call = Linq(shape.Plan.Stages[stage].Operator.ToString()).Call(items, Cs.Id(argument));
        return Cs.If(
            Cs.Binary(CsOperator.NotEqual, items.Member("GetType").Call(), exact),
            Cs.Body(Cs.Return(call)));
    }

    public static CsStatement Terminal(ChainShape shape, CsExpression carrier, CsExpression source)
    {
        var method = Linq(TerminalForms.Method(shape.Plan.Terminal.Kind));
        return Cs.If(
            Cs.Binary(CsOperator.Equal, carrier, Cs.Literal(null)),
            Cs.Body(Cs.Return(method.Call(NodeFactory.NullForgiving(source)))));
    }

    private static CsExpression Linq(string method) =>
        NodeFactory.TypeReference(Cs.Type(Enumerable)).Member(method);
}
