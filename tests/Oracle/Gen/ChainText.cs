using System.Text;
using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ChainText
{
    public static string RootType(RootKind root, Domain domain) => root switch
    {
        RootKind.Array => domain.Type + "[]",
        RootKind.List => "List<" + domain.Type + ">",
        _ => throw new NotSupportedException("No corpus root for " + root),
    };

    public static string RootType(ChainSpec chain) => RootType(chain.Root, chain.Shape.At(0));

    public static string Root(ChainSpec chain) => chain.Entry.Source(chain.Root, chain.Shape.At(0));

    public static string Expression(ChainSpec chain) =>
        Expression(chain.Shape, chain.Entry.NullLambda, "source", string.Empty, ExpressionOptions.None);

    public static string Expression(
        Shape shape,
        OperatorKind? nulled,
        string source,
        string prefix,
        ExpressionOptions options)
    {
        var text = new StringBuilder(source);
        var seen = new Dictionary<OperatorKind, int>();
        for (var position = 0; position < shape.Operators.Count; position++)
        {
            AppendDistinct(text, shape, position);
            var op = shape.Operators[position];
            var occurrence = seen.GetValueOrDefault(op);
            seen[op] = occurrence + 1;
            var isNull = nulled == op && occurrence == shape.Operators.Count(other => other == op) - 1;
            var gate = position == 0 ? options.Gate : null;
            var context = new LambdaContext(shape.At(position), shape.At(position + 1), prefix, gate, isNull);
            var lambda = LambdaShapes.Text(op, position, occurrence, context);
            if (options.Reenter is { } condition && position == shape.Operators.Count - 1)
            {
                lambda = "Trace.Pick<" + LambdaShapes.Delegate(op, context) + ">(" + condition + ", " + lambda + ")";
            }

            text.Append('.').Append(op).Append('(').Append(lambda).Append(')');
        }

        AppendDistinct(text, shape, shape.Operators.Count);
        return text.Append('.').Append(shape.Links[^1]).Append("()").ToString();
    }

    private static void AppendDistinct(StringBuilder text, Shape shape, int position)
    {
        if (shape.Outside is { Link: OutsideLink.Distinct } cut && cut.At == position)
        {
            text.Append(".Distinct()");
        }
    }
}
