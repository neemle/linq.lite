using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A part of a wrapper that is a string is read by its own members: System.Linq's calls would take its enumerator.
internal static class TextPart
{
    public static CsExpression? Root(ChainShape shape) =>
        shape.Plan.Collection is { Walk: CollectionWalk.Index } ? Cs.Id(ChainShape.ItemsName) : null;

    public static CsExpression? Operand(ChainShape shape) =>
        Wrapping.IsText(shape.Plan) ? Wrapping.Text(shape) : null;

    public static CsExpression Length(CsExpression text) => text.Member("Length");

    public static CsExpression Filled(CsExpression text) =>
        Cs.Binary(CsOperator.NotEqual, Length(text), Cs.Literal(0));

    public static CsExpression Front(CsExpression text) => NodeFactory.Index(text, Cs.Literal(0));

    public static CsExpression Back(CsExpression text) =>
        NodeFactory.Index(text, Cs.Binary(CsOperator.Subtract, Length(text), Cs.Literal(1)));

    public static CsExpression Holds(CsExpression text, CsExpression at) => Cs.Binary(
        CsOperator.LessThan, NodeFactory.Unsigned(at), NodeFactory.Unsigned(Length(text)));

    public static CsExpression Contains(CsExpression text, CsExpression sought) =>
        text.Member("Contains").Call(sought);
}
