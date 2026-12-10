using System.Text;
using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ChainText
{
    public static string Root(ChainSpec chain) => chain.Root switch
    {
        RootKind.Array => Corpus.ArrayLiteral(chain.Length),
        _ => throw new NotSupportedException("No corpus root for " + chain.Root),
    };

    public static string Expression(ChainSpec chain)
    {
        var text = new StringBuilder("source");
        var seen = new Dictionary<OperatorKind, int>();
        for (var position = 0; position < chain.Operators.Count; position++)
        {
            var op = chain.Operators[position];
            var occurrence = seen.GetValueOrDefault(op);
            seen[op] = occurrence + 1;
            text.Append('.').Append(op).Append('(').Append(LambdaShapes.Text(op, position, occurrence)).Append(')');
        }

        return text.Append('.').Append(chain.Terminal).Append("()").ToString();
    }
}
