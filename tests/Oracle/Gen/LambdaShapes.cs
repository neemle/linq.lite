using System.Globalization;
using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class LambdaShapes
{
    private static readonly string[] Predicates = ["x % 2 != 0", "x > 0", "x != 7"];

    private static readonly string[] Selectors = ["x * 2", "x - 1", "x + 10"];

    public static string Text(OperatorKind op, int position, int occurrence, CorpusEntry entry)
    {
        if (entry.NullLambda == op)
        {
            return op == OperatorKind.Where ? "(Func<int, bool>)null!" : "(Func<int, int>)null!";
        }

        var tag = op + position.ToString(CultureInfo.InvariantCulture);
        return op switch
        {
            OperatorKind.Where => "x => Trace.Pred(\"" + tag + "\", x, " + Predicates[occurrence % Predicates.Length] + ")",
            OperatorKind.Select => "x => Trace.Map(\"" + tag + "\", x, " + Selectors[occurrence % Selectors.Length] + ")",
            _ => throw new NotSupportedException("No lambda shape for operator " + op),
        };
    }
}
