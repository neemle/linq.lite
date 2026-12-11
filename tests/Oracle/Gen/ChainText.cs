using System.Text;
using LinqLite.Emit;

namespace LinqLite.Oracle;

internal sealed record ExpressionOptions(string? Gate, string? Reenter)
{
    public static readonly ExpressionOptions None = new(null, null);
}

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

    public static string Expression(ChainSpec chain) => Expression(chain.Shape, chain.Entry.NullLambda, "source", string.Empty, ExpressionOptions.None);

    public static string Expression(Shape shape, OperatorKind? nulled, string source, string prefix, ExpressionOptions options)
    {
        var text = new StringBuilder(source);
        var seen = new Dictionary<OperatorKind, int>();
        for (var position = 0; position < shape.Operators.Count; position++)
        {
            var op = shape.Operators[position];
            var occurrence = seen.GetValueOrDefault(op);
            seen[op] = occurrence + 1;
            var isNull = nulled == op && occurrence == shape.Operators.Count(other => other == op) - 1;
            var context = new LambdaContext(shape.At(position), shape.At(position + 1), prefix, position == 0 ? options.Gate : null, isNull);
            var lambda = LambdaShapes.Text(op, position, occurrence, context);
            if (options.Reenter is { } condition && position == shape.Operators.Count - 1)
            {
                lambda = "Trace.Pick<" + LambdaShapes.Delegate(op, context) + ">(" + condition + ", " + lambda + ")";
            }

            text.Append('.').Append(op).Append('(').Append(lambda).Append(')');
        }

        return text.Append('.').Append(shape.Terminal).Append("()").ToString();
    }
}
