using System.Text;
using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ChainText
{
    public static string RootType(RootKind root, Domain domain) => root switch
    {
        RootKind.Array => domain.Type + "[]",
        RootKind.List => "List<" + domain.Type + ">",
        _ when RootTraits.Generated(root) => "int[]",
        RootKind.Collection => "Walked",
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
        Func<OperatorKind, bool>? nulled,
        string source,
        string prefix,
        ExpressionOptions options) => shape.Calls is { } calls
            ? source + string.Concat(calls)
            : Walked(shape, nulled, source, prefix, options);

    private static string Walked(
        Shape shape,
        Func<OperatorKind, bool>? nulled,
        string source,
        string prefix,
        ExpressionOptions options)
    {
        var called = RootTraits.Generated(shape.Root);
        var text = new StringBuilder(called ? RootCorpus.Call(shape.Root, shape.At(0), source) : source);
        var seen = new Dictionary<OperatorKind, int>();
        var slots = ArgumentSlots.Of(shape).ToList();
        for (var position = 0; position < shape.Operators.Count; position++)
        {
            AppendOutside(text, shape, position);
            var op = shape.Operators[position];
            if (AppendSlot(text, shape, slots, position))
            {
                continue;
            }

            var occurrence = seen.GetValueOrDefault(op);
            seen[op] = occurrence + 1;
            var filters = OperatorTraits.Filters(op);
            var last = position == LastAt(shape.Operators, filters ? OperatorTraits.Filters : OperatorTraits.Maps);
            var gate = position == 0 ? options.Gate : null;
            var isNull = position == LastAt(shape.Operators, nulled);
            var context = new LambdaContext(shape.At(position), shape.At(position + 1), prefix, gate, isNull);
            var lambda = LambdaShapes.Text(op, position, occurrence, context);
            var method = filters ? nameof(OperatorKind.Where) : nameof(OperatorKind.Select);
            var flag = options.Rowed && last ? "row.Nulls" + method : null;
            var condition = position == shape.Operators.Count - 1 ? options.Reenter : null;
            var wrapped = Wrap(lambda, LambdaShapes.Delegate(op, context), flag, condition);
            text.Append('.').Append(OperatorTraits.Method(op)).Append('(').Append(wrapped).Append(')');
        }

        AppendOutside(text, shape, shape.Operators.Count);
        var argument = Argument(shape, prefix, options);
        return text.Append('.').Append(shape.Links[^1]).Append('(').Append(argument).Append(')').ToString();
    }

    public static int LastAt(IReadOnlyList<OperatorKind> operators, Func<OperatorKind, bool>? nulled) =>
        nulled is null ? -1 : operators.ToList().FindLastIndex(op => nulled(op));

    private static bool AppendSlot(StringBuilder text, Shape shape, List<ArgumentSlot> slots, int position)
    {
        var index = slots.FindIndex(slot => slot.Link == position);
        if (index < 0)
        {
            return false;
        }

        var argument = ArgumentSlots.Argument(shape, slots[index], index);
        var method = OperatorTraits.Method(shape.Operators[position]);
        text.Append('.').Append(method).Append('(').Append(argument).Append(')');
        return true;
    }

    private static string Argument(Shape shape, string prefix, ExpressionOptions options) =>
        TerminalForms.Folds(shape.Terminal) ? FoldShapes.Arguments(shape, prefix, options)
        : TerminalForms.Keys(shape.Terminal) ? FoldShapes.Keys(shape, prefix, options)
        : shape.Terminal == TerminalKind.SequenceEqual ? FoldShapes.Second(shape, options)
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
        return Wrap(lambda, LambdaShapes.PredicateType(context), flag, options.Reenter);
    }

    private static string Wrap(string lambda, string delegateType, string? flag, string? condition)
    {
        var text = flag is null ? lambda : "Trace.Nulled<" + delegateType + ">(" + flag + ", " + lambda + ")";
        return condition is null ? text : "Trace.Pick<" + delegateType + ">(" + condition + ", " + text + ")";
    }

    private static void AppendOutside(StringBuilder text, Shape shape, int position)
    {
        if (shape.Outside is { Link: OutsideLink.Cast } cut && cut.At == position)
        {
            text.Append(".Cast<").Append(shape.At(position).Type).Append(">()");
        }
    }
}
