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

    public static string Expression(ChainSpec chain) => Expression(
        chain.Shape,
        chain.Entry.NullLambda,
        "source",
        string.Empty,
        ExpressionOptions.None with { NullTerminal = chain.Entry.NullsTerminal, NullResult = chain.Entry.NullsResult });

    public static string Expression(
        Shape shape,
        OperatorKind? nulled,
        string source,
        string prefix,
        ExpressionOptions options)
    {
        var text = new StringBuilder(source);
        var seen = new Dictionary<OperatorKind, int>();
        var slots = ArgumentSlots.Of(shape).ToList();
        for (var position = 0; position < shape.Operators.Count; position++)
        {
            AppendDistinct(text, shape, position);
            var op = shape.Operators[position];
            if (AppendSlot(text, shape, slots, position))
            {
                continue;
            }

            var occurrence = seen.GetValueOrDefault(op);
            seen[op] = occurrence + 1;
            var last = occurrence == shape.Operators.Count(other => other == op) - 1;
            var gate = position == 0 ? options.Gate : null;
            var isNull = nulled == op && last;
            var context = new LambdaContext(shape.At(position), shape.At(position + 1), prefix, gate, isNull);
            var lambda = LambdaShapes.Text(op, position, occurrence, context);
            var flag = options.Rowed && last ? "row.Nulls" + op : null;
            var condition = position == shape.Operators.Count - 1 ? options.Reenter : null;
            text.Append('.').Append(op).Append('(').Append(Wrap(lambda, op, context, flag, condition)).Append(')');
        }

        AppendDistinct(text, shape, shape.Operators.Count);
        var argument = Argument(shape, prefix, options);
        return text.Append('.').Append(shape.Links[^1]).Append('(').Append(argument).Append(')').ToString();
    }

    private static bool AppendSlot(StringBuilder text, Shape shape, List<ArgumentSlot> slots, int position)
    {
        var index = slots.FindIndex(slot => slot.Link == position);
        if (index < 0)
        {
            return false;
        }

        var argument = ArgumentSlots.Argument(shape, slots[index], index);
        text.Append('.').Append(shape.Operators[position]).Append('(').Append(argument).Append(')');
        return true;
    }

    private static string Argument(Shape shape, string prefix, ExpressionOptions options) =>
        TerminalForms.Folds(shape.Terminal) ? FoldShapes.Arguments(shape, prefix, options)
        : ArgumentSweep.Applies(shape.Terminal) ? ArgumentSweep.Name
        : Predicate(shape, prefix, options);

    private static string Predicate(Shape shape, string prefix, ExpressionOptions options)
    {
        if (!TerminalForms.TakesPredicate(shape.Terminal))
        {
            return string.Empty;
        }

        var position = shape.Operators.Count;
        var context = new LambdaContext(shape.At(position), shape.At(position), prefix, null, options.NullTerminal);
        var lambda = LambdaShapes.Terminal(shape.Terminal, position, context);
        var flag = options.Rowed ? "row.NullsTerminal" : null;
        return Wrap(lambda, OperatorKind.Where, context, flag, options.Reenter);
    }

    private static string Wrap(string lambda, OperatorKind op, LambdaContext context, string? flag, string? condition)
    {
        var delegateType = LambdaShapes.Delegate(op, context);
        var text = flag is null ? lambda : "Trace.Nulled<" + delegateType + ">(" + flag + ", " + lambda + ")";
        return condition is null ? text : "Trace.Pick<" + delegateType + ">(" + condition + ", " + text + ")";
    }

    private static void AppendDistinct(StringBuilder text, Shape shape, int position)
    {
        if (shape.Outside is { Link: OutsideLink.Distinct } cut && cut.At == position)
        {
            text.Append(".Distinct()");
        }
    }
}
