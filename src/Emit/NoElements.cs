using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class NoElements
{
    public static CsStatement Raise(ChainShape shape)
    {
        var element = TypeText.Parse(shape.SignatureText(shape.TerminalIndex));
        var empty = NodeFactory.Generic("global::System.Array", "Empty", element).Call();
        var method = TerminalForms.Method(shape.Plan.Terminal.Kind);
        var arguments = TerminalForms.TakesPredicate(shape.Plan.Terminal.Kind)
            ? shape.Plan.Terminal.Arguments.Select(argument => Cs.Id(argument.Name))
            : [];
        var raising = NodeFactory.Generic("global::System.Linq.Enumerable", method, element);
        return Cs.Return(raising.Call([empty, .. arguments]));
    }
}
