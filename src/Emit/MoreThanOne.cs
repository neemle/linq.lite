using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class MoreThanOne
{
    public static CsStatement Raise(ChainShape shape)
    {
        var element = TypeText.Parse(shape.SignatureText(shape.TerminalIndex));
        var two = NodeFactory.Generic("global::System.GC", "AllocateArray", element).Call(Cs.Literal(2));
        var method = TerminalForms.Method(shape.Plan.Terminal.Kind);
        var always = Cs.Lambda(Cs.Literal(true), Cs.LambdaParameter("_", null, null)) with { IsStatic = true };
        var accepting = shape.Plan.Terminal.Arguments.Select(argument => NodeFactory.Named(argument.Name, always));
        var raising = NodeFactory.Generic("global::System.Linq.Enumerable", method, element).Call([two, .. accepting]);
        return Cs.Return(NodeFactory.NullForgiving(raising));
    }
}
