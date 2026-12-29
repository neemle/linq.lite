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
        var indexed = OperatorTraits.Indexed(op);
        var body = op switch
        {
            _ when OperatorTraits.Filters(op) => plain
                ? PlainPredicate(tag, occurrence, context.Gate, indexed)
                : TypedPredicate(tag, occurrence, context.Gate, indexed),
            _ when OperatorTraits.Maps(op) => plain
                ? PlainSelector(tag, occurrence, context.Gate, indexed)
                : TypedSelector(tag, occurrence, context, indexed),
            _ => throw new NotSupportedException("No lambda shape for operator " + op),
        };
        return (indexed ? "(x, i) => " : "x => ") + body;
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

    public static string Delegate(OperatorKind op, LambdaContext context)
    {
        var taken = context.From.Type + (OperatorTraits.Indexed(op) ? ", int" : string.Empty);
        return "Func<" + taken + ", " + (OperatorTraits.Filters(op) ? "bool" : context.To.Type) + ">";
    }

    public static string PredicateType(LambdaContext context) => "Func<" + context.From.Type + ", bool>";

    private static string PlainPredicate(string tag, int occurrence, string? gate, bool indexed)
    {
        var predicate = Over(Predicates[occurrence % Predicates.Length], "x", indexed);
        return Called("Pred", indexed) + tag + ", x, " + Index(indexed) + Gated(gate, predicate) + ")";
    }

    private static string PlainSelector(string tag, int occurrence, string? gate, bool indexed)
    {
        var selector = Over(Selectors[occurrence % Selectors.Length], "x", indexed);
        var answer = gate is null ? selector : "(" + gate + ") ? " + selector + " : 0";
        return Called("Map", indexed) + tag + ", x, " + Index(indexed) + answer + ")";
    }

    private static string TypedPredicate(string tag, int occurrence, string? gate, bool indexed)
    {
        var predicate = Over(Predicates[occurrence % Predicates.Length], Key, indexed);
        var taken = tag + ", Trace.Show(x), " + Key + ", " + Index(indexed);
        return Called("PredK", indexed) + taken + Gated(gate, predicate) + ")";
    }

    private static string TypedSelector(string tag, int occurrence, LambdaContext context, bool indexed)
    {
        var selector = Over(Selectors[occurrence % Selectors.Length], Key, indexed);
        var taken = tag + ", Trace.Show(x), " + Key + ", " + Index(indexed);
        return Called("MapK", indexed) + taken + context.To.Make(selector) + ")";
    }

    // An index lambda computes from its value plus its index, so a wrong index changes the result, not only the trace.
    private static string Over(string expression, string value, bool indexed) =>
        expression.Replace("x", indexed ? "(" + value + " + i)" : value, StringComparison.Ordinal);

    private static string Called(string name, bool indexed) =>
        "Trace." + name + (indexed ? "I(" : "(");

    private static string Index(bool indexed) => indexed ? "i, " : string.Empty;

    private static string Gated(string? gate, string predicate) =>
        gate is null ? predicate : "(" + gate + ") && " + predicate;
}
