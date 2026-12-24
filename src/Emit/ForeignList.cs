using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A List<T> subclass may re-implement what System.Linq reads: Count asks its ICollection<T>, others stay System.Linq's.
internal static class ForeignList
{
    private const string Enumerable = "global::System.Linq.Enumerable";

    private const string Collection = "global::System.Collections.Generic.ICollection";

    public static CsStatement Link(ChainShape shape, int stage, string argument)
    {
        var source = Cs.Id("source");
        var other = Cs.Binary(
            CsOperator.NotEqual, source.Member("GetType").Call(), NodeFactory.TypeOf(shape.Root));
        var foreign = Cs.Binary(
            CsOperator.AndAlso, Cs.Binary(CsOperator.NotEqual, source, Cs.Literal(null)), other);
        var handed = Counts(shape)
            ? source
            : Linq(shape.Plan.Stages[stage].Operator.ToString()).Call(source, Cs.Id(argument));
        return Cs.If(foreign, Cs.Body(Cs.Return(handed)));
    }

    public static CsExpression Terminal(ChainShape shape, CsExpression source)
    {
        var held = NodeFactory.NullForgiving(source);
        if (!Counts(shape))
        {
            return Linq(TerminalForms.Method(shape.Plan.Terminal.Kind)).Call(held);
        }

        var element = TypeText.Parse(shape.SignatureText(shape.TerminalIndex));
        return WrappedTerminal.OneMore(NodeFactory.Cast(Cs.Generic(Collection, element), held).Member("Count"));
    }

    private static bool Counts(ChainShape shape) => shape.Emission == TerminalEmission.WrappedCount;

    private static CsExpression Linq(string method) =>
        NodeFactory.TypeReference(Cs.Type(Enumerable)).Member(method);
}
