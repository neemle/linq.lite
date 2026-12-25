using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Arithmetic that wraps, as System.Linq is compiled: no operation takes the overflow setting of the consumer.
internal static class Arithmetic
{
    public static CsExpression Sum(CsExpression left, CsExpression right) =>
        NodeFactory.Unchecked(Cs.Binary(CsOperator.Add, left, right));

    public static CsExpression Difference(CsExpression left, CsExpression right) =>
        NodeFactory.Unchecked(Cs.Binary(CsOperator.Subtract, left, right));

    public static CsExpression Product(CsExpression left, CsExpression right) =>
        NodeFactory.Unchecked(Cs.Binary(CsOperator.Multiply, left, right));

    public static CsExpression Negated(CsExpression value) =>
        NodeFactory.Unchecked(Cs.Unary(CsOperator.Negate, value));

    public static CsExpression Narrowed(CsExpression value) => Converted("int", value);

    public static CsExpression Converted(string type, CsExpression value) =>
        NodeFactory.Unchecked(NodeFactory.Cast(Cs.Type(type), value));

    public static CsExpression Taken(CsExpression counter) => NodeFactory.Unchecked(Cs.PostIncrement(counter));

    public static CsExpression Next(CsExpression counter) => Cs.Assign(counter, Sum(counter, Cs.Literal(1)));

    public static CsExpression Previous(CsExpression counter) =>
        Cs.Assign(counter, Difference(counter, Cs.Literal(1)));
}
