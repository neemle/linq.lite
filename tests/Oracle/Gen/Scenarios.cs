using System.Text;
using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class Scenarios
{
    private const string Reenter = "depth <= 0 || Trace.Touch(H(depth - 1)) == 0";

    private const string FlipSource = "            Trace.Flip(source);\n";

    private const string KeepResult = "            Trace.Keep(() => Trace.Show(result));\n";

    private const string KeepFirst =
        "        outcomes.Add(first is null ? \"-\" : Trace.Show(first));\n"
        + "        Trace.Keep(() => first is null ? \"-\" : Trace.Show(first));\n";

    public static string HelperName(string method) => "H" + method[1..];

    public static string Plain(string name, ChainSpec chain)
    {
        var id = Quote(chain);
        return Head(name, chain) + "        try\n        {\n"
            + "            " + ChainText.RootType(chain) + " source = " + ChainText.Root(chain) + ";\n"
            + "            var before = Trace.Snapshot(source);\n"
            + SlotValues.Declarations(chain.Shape)
            + Finish(chain, id)
            + Catch(id);
    }

    private static string Finish(ChainSpec chain, string id) =>
        ArgumentSweep.Sweeps(chain)
            ? ArgumentSweep.Statements(id, chain, ChainText.Expression(chain), Counts(chain))
            : "            var result = " + ChainText.Expression(chain) + ";\n" + RowText.Recorded(id);

    // A chain of the table has no row, so the counts of its links stand in its method.
    private static string Counts(ChainSpec chain) =>
        ArgumentSlots.Of(chain.Shape).Count > 0
            ? ArgumentSlots.Source(chain.Shape, chain.Entry)
            : string.Empty;

    public static string Twice(string name, ChainSpec chain)
    {
        var source = "        " + ChainText.RootType(chain) + " source = row.Source;\n";
        var expression = ChainText.Expression(chain.Shape, null, "source", string.Empty, ExpressionOptions.Rows);
        var head = RowText.Head(name, chain) + source + ArgumentSweep.Declaration(chain);
        return head + Rounds(chain, expression, FlipSource);
    }

    public static string Nested(string name, ChainSpec chain)
    {
        var inner = chain.Shape.Inner!;
        var helper = HelperName(name);
        var innerSource = ChainText.RootType(inner.Root, Domain.Int) + " source = " + InnerSource(inner.Root) + ";\n";
        var innerExpression = ChainText.Expression(inner, null, "source", "N", ExpressionOptions.None);
        var innerBody = "    private static " + ResultType(inner) + " " + helper + "(int x)\n    {\n"
            + "        " + innerSource + "        return " + innerExpression + ";\n    }\n\n";
        var options = new ExpressionOptions("Trace.Touch(" + helper + "(x)) == 0", null, true);
        return innerBody + Outer(name, chain, options);
    }

    public static string Recursive(string name, ChainSpec chain) => Recursion(name, chain, Options(name, true));

    public static string Configuring(string name, ChainSpec chain) => Recursion(name, chain, Options(name, false));

    private static ExpressionOptions Options(string name, bool gate)
    {
        var condition = Reenter.Replace("H(", HelperName(name) + "(row, ", StringComparison.Ordinal);
        return gate ? new ExpressionOptions(condition, null, true) : new ExpressionOptions(null, condition, true);
    }

    private static string Recursion(string name, ChainSpec chain, ExpressionOptions options)
    {
        var helper = HelperName(name);
        var expression = ChainText.Expression(chain.Shape, null, "source", string.Empty, options);
        var rowType = "Row<" + ChainText.RootType(chain) + ">";
        var signature = "    private static " + ResultType(chain.Shape) + " " + helper;
        return signature + "(" + rowType + " row, int depth)\n    {\n"
            + "        " + ChainText.RootType(chain) + " source = Trace.Copy(row.Source)!;\n"
            + ArgumentSweep.Declaration(chain)
            + "        if (Trace.Round == 1)\n        {\n            Trace.Flip(source);\n        }\n\n"
            + "        return " + expression + ";\n    }\n\n"
            + RowText.Head(name, chain) + Rounds(chain, helper + "(row, 2)", string.Empty);
    }

    private static string Rounds(ChainSpec chain, string call, string beforeRound)
    {
        var keep = RowText.Keeps(chain.Terminal);
        var text = new StringBuilder("        var outcomes = new List<string>();\n");
        if (keep)
        {
            text.Append("        ").Append(ResultType(chain.Shape)).Append("? first = null;\n");
        }

        text.Append("        for (var round = 0; round < 2; round++)\n        {\n            Trace.Round = round;\n");
        if (beforeRound.Length > 0)
        {
            text.Append("            if (round == 1)\n            {\n").Append(beforeRound).Append("            }\n\n");
        }

        text.Append("            try\n            {\n                var result = ").Append(call).Append(";\n");
        text.Append(keep ? "                first ??= result;\n" : string.Empty);
        text.Append("                outcomes.Add(Trace.Show(result));\n            }\n");
        text.Append("            catch (Exception e)\n            {\n");
        text.Append("                outcomes.Add(Trace.Failure(e));\n            }\n\n");
        text.Append("            Trace.Disarm();\n        }\n\n");
        text.Append(keep ? KeepFirst : string.Empty);
        text.Append("        return Trace.Record(row.Id, string.Join(\"|\", outcomes));\n");
        return text.Append("    }\n").ToString();
    }

    private static string Outer(string name, ChainSpec chain, ExpressionOptions options)
    {
        var expression = ChainText.Expression(chain.Shape, null, "source", string.Empty, options);
        var keep = RowText.Keeps(chain.Terminal) ? KeepResult : string.Empty;
        return RowText.Head(name, chain) + ArgumentSweep.Declaration(chain) + "        try\n        {\n"
            + "            " + ChainText.RootType(chain) + " source = row.Source;\n"
            + "            var result = " + expression + ";\n"
            + keep
            + "            return Trace.Record(row.Id, Trace.Show(result));\n"
            + RowText.Catch;
    }

    private static string Head(string name, ChainSpec chain) =>
        "    private static string " + name + "()\n    {\n        Trace.Reset(" + chain.Entry.Arming + ");\n";

    private static string Catch(string id) =>
        "        }\n        catch (Exception e)\n        {\n"
        + "            return Trace.Record(" + id + ", Trace.Failure(e));\n        }\n    }\n";

    private static string Quote(ChainSpec chain) => "\"" + chain.Id + "\"";

    private static string ResultType(Shape shape)
    {
        if (TerminalForms.Folds(shape.Terminal))
        {
            return FoldShapes.Result(shape).Type;
        }

        var element = shape.At(shape.Operators.Count);
        var type = TerminalForms.ResultType(shape.Terminal, element.Type);
        return TerminalForms.ReturnsElement(shape.Terminal) && !element.Reference
            ? element.Type
            : type.Replace("global::System.Collections.Generic.", string.Empty, StringComparison.Ordinal);
    }

    private static string InnerSource(RootKind root) =>
        root == RootKind.Array ? "new int[] { x % 3, 2, 5 }" : "new List<int> { x % 3, 2, 5 }";
}
