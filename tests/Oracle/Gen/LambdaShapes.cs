using System.Globalization;
using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class LambdaShapes
{
    private const string Key = "Trace.Key(x)";

    private static readonly string[] Predicates = ["x % 2 != 0", "x > 0", "x != 7"];

    private static readonly string[] Selectors = ["x * 2", "x - 1", "x + 10"];

    private static readonly Dictionary<TerminalKind, string> TerminalPredicates = new()
    {
        [TerminalKind.CountPredicate] = "x > 0",
        [TerminalKind.AnyPredicate] = "x > 4",
        [TerminalKind.AllPredicate] = "x != 7",
        [TerminalKind.FirstPredicate] = "x != 7",
        [TerminalKind.FirstOrDefaultPredicate] = "x != 7",
        [TerminalKind.LastPredicate] = "x != 7",
        [TerminalKind.LastOrDefaultPredicate] = "x != 7",
        [TerminalKind.SinglePredicate] = "x != 7",
        [TerminalKind.SingleOrDefaultPredicate] = "x != 7",
    };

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
        var body = op switch
        {
            _ when OperatorTraits.Filters(op) => plain
                ? PlainPredicate(tag, occurrence, context.Gate)
                : TypedPredicate(tag, occurrence, context.Gate),
            _ when OperatorTraits.Maps(op) => plain
                ? PlainSelector(tag, occurrence, context.Gate)
                : TypedSelector(tag, occurrence, context),
            _ => throw new NotSupportedException("No lambda shape for operator " + op),
        };
        return "x => " + body;
    }

    private static readonly Dictionary<TerminalKind, string> Decisive = new()
    {
        [TerminalKind.CountPredicate] = "null",
        [TerminalKind.AnyPredicate] = "true",
        [TerminalKind.AllPredicate] = "false",
        [TerminalKind.FirstPredicate] = "true",
        [TerminalKind.FirstOrDefaultPredicate] = "true",
        [TerminalKind.LastPredicate] = "true",
        [TerminalKind.LastOrDefaultPredicate] = "true",
        [TerminalKind.SinglePredicate] = "true",
        [TerminalKind.SingleOrDefaultPredicate] = "true",
    };

    public static string Terminal(TerminalKind kind, int position, LambdaContext context)
    {
        if (context.IsNull)
        {
            return "(" + PredicateType(context) + ")null!";
        }

        var number = position.ToString(CultureInfo.InvariantCulture);
        var tag = "\"" + context.TagPrefix + TerminalForms.Method(kind) + number + "\"";
        var expression = TerminalPredicates[kind];
        if (context.From == Domain.Int)
        {
            return "x => Trace.PredT(" + tag + ", x, " + expression + ", " + Decisive[kind] + ")";
        }

        var keyed = expression.Replace("x", Key, StringComparison.Ordinal);
        return "x => Trace.PredKT(" + tag + ", Trace.Show(x), " + Key + ", " + keyed + ", " + Decisive[kind] + ")";
    }

    public static string Delegate(OperatorKind op, LambdaContext context) => OperatorTraits.Filters(op)
        ? PredicateType(context)
        : "Func<" + context.From.Type + ", " + context.To.Type + ">";

    public static string PredicateType(LambdaContext context) => "Func<" + context.From.Type + ", bool>";

    private static string PlainPredicate(string tag, int occurrence, string? gate) =>
        "Trace.Pred(" + tag + ", x, " + Gated(gate, Predicates[occurrence % Predicates.Length]) + ")";

    private static string PlainSelector(string tag, int occurrence, string? gate)
    {
        var selector = Selectors[occurrence % Selectors.Length];
        return "Trace.Map(" + tag + ", x, " + (gate is null ? selector : "(" + gate + ") ? " + selector + " : 0") + ")";
    }

    private static string TypedPredicate(string tag, int occurrence, string? gate)
    {
        var predicate = Predicates[occurrence % Predicates.Length].Replace("x", Key, StringComparison.Ordinal);
        return "Trace.PredK(" + tag + ", Trace.Show(x), " + Key + ", " + Gated(gate, predicate) + ")";
    }

    private static string TypedSelector(string tag, int occurrence, LambdaContext context)
    {
        var selector = Selectors[occurrence % Selectors.Length].Replace("x", Key, StringComparison.Ordinal);
        return "Trace.MapK(" + tag + ", Trace.Show(x), " + Key + ", " + context.To.Make(selector) + ")";
    }

    private static string Gated(string? gate, string predicate) =>
        gate is null ? predicate : "(" + gate + ") && " + predicate;
}
