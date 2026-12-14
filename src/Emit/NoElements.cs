using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class NoElements
{
    public static CsStatement Raise(ChainShape shape)
    {
        var element = TypeText.Parse(shape.SignatureText(shape.TerminalIndex));
        var empty = Generic("global::System.Array", "Empty", element).Call();
        var method = TerminalForms.Method(shape.Plan.Terminal.Kind);
        return Cs.Return(Generic("global::System.Linq.Enumerable", method, element).Call(empty));
    }

    private static CsExpression Generic(string type, string method, CsType element) =>
        NodeFactory.TypeReference(Cs.Type(type)).Member(method) with { TypeArguments = new Values<CsType>([element]) };
}
