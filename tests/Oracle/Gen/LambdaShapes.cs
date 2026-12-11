using System.Globalization;
using LinqLite.Emit;

namespace LinqLite.Oracle;

internal sealed record LambdaContext(Domain From, Domain To, string TagPrefix, string? Gate, bool IsNull)
{
    public static LambdaContext Plain(bool isNull) => new(Domain.Int, Domain.Int, string.Empty, null, isNull);
}

internal static class LambdaShapes
{
    private static readonly string[] Predicates = ["x % 2 != 0", "x > 0", "x != 7"];

    private static readonly string[] Selectors = ["x * 2", "x - 1", "x + 10"];

    public static string Text(OperatorKind op, int position, int occurrence, bool isNull) =>
        Text(op, position, occurrence, LambdaContext.Plain(isNull));

    public static string Text(OperatorKind op, int position, int occurrence, LambdaContext context)
    {
        if (context.IsNull)
        {
            return "(" + Delegate(op, context) + ")null!";
        }

        var tag = "\"" + context.TagPrefix + op + position.ToString(CultureInfo.InvariantCulture) + "\"";
        var plain = context.From == Domain.Int && context.To == Domain.Int;
        return op switch
        {
            OperatorKind.Where => "x => " + (plain ? PlainPredicate(tag, occurrence, context.Gate) : TypedPredicate(tag, occurrence, context.Gate)),
            OperatorKind.Select => "x => " + (plain ? PlainSelector(tag, occurrence, context.Gate) : TypedSelector(tag, occurrence, context)),
            _ => throw new NotSupportedException("No lambda shape for operator " + op),
        };
    }

    public static string Delegate(OperatorKind op, LambdaContext context) => op == OperatorKind.Where
        ? "Func<" + context.From.Type + ", bool>"
        : "Func<" + context.From.Type + ", " + context.To.Type + ">";

    private static string PlainPredicate(string tag, int occurrence, string? gate) =>
        "Trace.Pred(" + tag + ", x, " + Gated(gate, Predicates[occurrence % Predicates.Length]) + ")";

    private static string PlainSelector(string tag, int occurrence, string? gate) =>
        "Trace.Map(" + tag + ", x, " + (gate is null ? Selectors[occurrence % Selectors.Length] : "(" + gate + ") ? " + Selectors[occurrence % Selectors.Length] + " : 0") + ")";

    private static string TypedPredicate(string tag, int occurrence, string? gate) =>
        "Trace.PredK(" + tag + ", Trace.Show(x), Trace.Key(x), " + Gated(gate, Predicates[occurrence % Predicates.Length].Replace("x", "Trace.Key(x)", StringComparison.Ordinal)) + ")";

    private static string TypedSelector(string tag, int occurrence, LambdaContext context) =>
        "Trace.MapK(" + tag + ", Trace.Show(x), Trace.Key(x), " + context.To.Make(Selectors[occurrence % Selectors.Length].Replace("x", "Trace.Key(x)", StringComparison.Ordinal)) + ")";

    private static string Gated(string? gate, string predicate) => gate is null ? predicate : "(" + gate + ") && " + predicate;
}
