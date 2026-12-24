using System.Globalization;
using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class FoldShapes
{
    private const string Folded = "unchecked(Trace.Key(a) * 31 + Trace.Key(x))";

    private const string Selected = "unchecked(Trace.Key(a) + 1000)";

    public static Domain Accumulator(Shape shape) =>
        TerminalForms.Argument(shape.Terminal) == TerminalArgumentForm.Fold ? Element(shape) : Element(shape).Next;

    public static Domain Result(Shape shape) =>
        TerminalForms.Argument(shape.Terminal) == TerminalArgumentForm.SelectedFold
            ? Element(shape).Next.Next
            : Accumulator(shape);

    public static string Arguments(Shape shape, string prefix, ExpressionOptions options)
    {
        var form = TerminalForms.Argument(shape.Terminal);
        var func = Func(shape, prefix, options);
        return form == TerminalArgumentForm.Fold ? func
            : form == TerminalArgumentForm.SeededFold ? ArgumentSweep.Name + ", " + func
            : ArgumentSweep.Name + ", " + func + ", " + Selector(shape, prefix, options);
    }

    // SequenceEqual's second sequence: a short array of the element's domain, or none.
    public static string Second(Shape shape, ExpressionOptions options)
    {
        var element = Element(shape);
        var type = "System.Collections.Generic.IEnumerable<" + element.Type + ">";
        var items = "new " + element.Type + "[] { " + element.Make("3") + ", " + element.Make("4") + " }";
        var flag = options.Rowed ? "row.NullsTerminal" : null;
        return Wrap(type, items, options.NullTerminal, flag, options.Reenter);
    }

    // ToDictionary's selectors: the key of an element and, for its second overload, another value of its domain.
    public static string Keys(Shape shape, string prefix, ExpressionOptions options)
    {
        var element = Element(shape);
        var keyType = "Func<" + element.Type + ", int>";
        var key = "x => Trace.Fold(" + Tag(shape, prefix, "Key") + ", Trace.Show(x), Trace.Key(x))";
        var flag = options.Rowed ? "row.NullsTerminal" : null;
        var keys = Wrap(keyType, key, options.NullTerminal, flag, options.Reenter);
        if (TerminalForms.Argument(shape.Terminal) == TerminalArgumentForm.KeySelector)
        {
            return keys;
        }

        var valueType = "Func<" + element.Type + ", " + element.Type + ">";
        var value = "x => Trace.Fold(" + Tag(shape, prefix, "Value") + ", Trace.Show(x), "
            + element.Make("unchecked(Trace.Key(x) + 1000)") + ")";
        var nulls = options.Rowed ? "row.NullsResult" : null;
        return keys + ", " + Wrap(valueType, value, options.NullResult, nulls, options.Reenter);
    }

    private static string Func(Shape shape, string prefix, ExpressionOptions options)
    {
        var accumulator = Accumulator(shape);
        var type = "Func<" + accumulator.Type + ", " + Element(shape).Type + ", " + accumulator.Type + ">";
        var lambda = "(a, x) => Trace.Fold(" + Tag(shape, prefix, TerminalForms.Method(shape.Terminal))
            + ", Trace.Show(a) + \",\" + Trace.Show(x), " + accumulator.Make(Folded) + ")";
        var flag = options.Rowed ? "row.NullsTerminal" : null;
        return Wrap(type, lambda, options.NullTerminal, flag, options.Reenter);
    }

    private static string Selector(Shape shape, string prefix, ExpressionOptions options)
    {
        var result = Result(shape);
        var type = "Func<" + Accumulator(shape).Type + ", " + result.Type + ">";
        var tag = Tag(shape, prefix, "Result");
        var lambda = "a => Trace.Fold(" + tag + ", Trace.Show(a), " + result.Make(Selected) + ")";
        var flag = options.Rowed ? "row.NullsResult" : null;
        return Wrap(type, lambda, options.NullResult, flag, options.Reenter);
    }

    private static string Wrap(string type, string lambda, bool isNull, string? flag, string? condition)
    {
        if (isNull)
        {
            return "(" + type + ")null!";
        }

        var text = flag is null ? lambda : "Trace.Nulled<" + type + ">(" + flag + ", " + lambda + ")";
        return condition is null ? text : "Trace.Pick<" + type + ">(" + condition + ", " + text + ")";
    }

    private static string Tag(Shape shape, string prefix, string name) =>
        "\"" + prefix + name + shape.Operators.Count.ToString(CultureInfo.InvariantCulture) + "\"";

    private static Domain Element(Shape shape) => shape.At(shape.Operators.Count);
}
