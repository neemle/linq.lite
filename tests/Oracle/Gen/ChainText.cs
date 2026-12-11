using System.Text;
using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ChainText
{
    public static string RootType(ChainSpec chain) => chain.Root switch
    {
        RootKind.Array => "int[]",
        RootKind.List => "List<int>",
        _ => throw new NotSupportedException("No corpus root for " + chain.Root),
    };

    public static string Root(ChainSpec chain) => chain.Entry.Source(chain.Root);

    public static string Expression(ChainSpec chain)
    {
        var text = new StringBuilder("source");
        var seen = new Dictionary<OperatorKind, int>();
        for (var position = 0; position < chain.Operators.Count; position++)
        {
            var op = chain.Operators[position];
            var occurrence = seen.GetValueOrDefault(op);
            seen[op] = occurrence + 1;
            text.Append('.').Append(op).Append('(').Append(LambdaShapes.Text(op, position, occurrence, IsNulled(chain, op, occurrence))).Append(')');
        }

        return text.Append('.').Append(chain.Terminal).Append("()").ToString();
    }

    private static bool IsNulled(ChainSpec chain, OperatorKind op, int occurrence) =>
        chain.Entry.NullLambda == op && occurrence == chain.Operators.Count(other => other == op) - 1;
}
