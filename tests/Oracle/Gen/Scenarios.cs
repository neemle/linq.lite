using System.Text;
using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class Scenarios
{
    private const string Reenter = "depth <= 0 || Trace.Touch(H(depth - 1)) == 0";

    private const string FlipSource = "            Trace.Flip(source);\n";

    public static string Plain(string name, ChainSpec chain)
    {
        var id = Quote(chain);
        return Head(name, chain) + "        try\n        {\n"
            + "            " + ChainText.RootType(chain) + " source = " + ChainText.Root(chain) + ";\n"
            + "            var before = Trace.Snapshot(source);\n"
            + "            var result = " + ChainText.Expression(chain) + ";\n"
            + "            return Trace.Record(" + id + ", Trace.Show(result) + Trace.Guard(source, result, before));\n"
            + Catch(id);
    }

    public static string Twice(string name, ChainSpec chain)
    {
        var source = "        " + ChainText.RootType(chain) + " source = " + ChainText.Root(chain) + ";\n";
        return Head(name, chain) + source + Rounds(chain, ChainText.Expression(chain), FlipSource);
    }

    public static string Nested(string name, ChainSpec chain)
    {
        var inner = chain.Shape.Inner!;
        var helper = "H" + name[1..];
        var innerSource = ChainText.RootType(inner.Root, Domain.Int) + " source = " + InnerSource(inner.Root) + ";\n";
        var innerExpression = ChainText.Expression(inner, null, "source", "N", ExpressionOptions.None);
        var innerBody = "    private static " + ResultType(inner) + " " + helper + "(int x)\n    {\n"
            + "        " + innerSource + "        return " + innerExpression + ";\n    }\n\n";
        var options = new ExpressionOptions("Trace.Touch(" + helper + "(x)) == 0", null);
        return innerBody + Outer(name, chain, options);
    }

    public static string Recursive(string name, ChainSpec chain) => Recursion(name, chain, Options(name, true));

    public static string Configuring(string name, ChainSpec chain) => Recursion(name, chain, Options(name, false));

    private static ExpressionOptions Options(string name, bool gate)
    {
        var condition = Reenter.Replace("H(", "H" + name[1..] + "(", StringComparison.Ordinal);
        return gate ? new ExpressionOptions(condition, null) : new ExpressionOptions(null, condition);
    }

    private static string Recursion(string name, ChainSpec chain, ExpressionOptions options)
    {
        var helper = "H" + name[1..];
        var expression = ChainText.Expression(chain.Shape, chain.Entry.NullLambda, "source", string.Empty, options);
        return "    private static " + ResultType(chain.Shape) + " " + helper + "(int depth)\n    {\n"
            + "        " + ChainText.RootType(chain) + " source = " + ChainText.Root(chain) + ";\n"
            + "        if (Trace.Round == 1)\n        {\n            Trace.Flip(source);\n        }\n\n"
            + "        return " + expression + ";\n    }\n\n"
            + Head(name, chain) + Rounds(chain, helper + "(2)", string.Empty);
    }

    private static string Rounds(ChainSpec chain, string call, string beforeRound)
    {
        var keep = chain.Terminal == TerminalKind.ToList;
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
        text.Append(keep ? "        outcomes.Add(first is null ? \"-\" : Trace.Show(first));\n" : string.Empty);
        text.Append("        return Trace.Record(").Append(Quote(chain)).Append(", string.Join(\"|\", outcomes));\n");
        return text.Append("    }\n").ToString();
    }

    private static string Outer(string name, ChainSpec chain, ExpressionOptions options)
    {
        var id = Quote(chain);
        var expression = ChainText.Expression(chain.Shape, chain.Entry.NullLambda, "source", string.Empty, options);
        return Head(name, chain) + "        try\n        {\n"
            + "            " + ChainText.RootType(chain) + " source = " + ChainText.Root(chain) + ";\n"
            + "            var result = " + expression + ";\n"
            + "            return Trace.Record(" + id + ", Trace.Show(result));\n"
            + Catch(id);
    }

    private static string Head(string name, ChainSpec chain) =>
        "    private static string " + name + "()\n    {\n        Trace.Reset(" + chain.Entry.Arming + ");\n";

    private static string Catch(string id) =>
        "        }\n        catch (Exception e)\n        {\n"
        + "            return Trace.Record(" + id + ", Trace.Failure(e));\n        }\n    }\n";

    private static string Quote(ChainSpec chain) => "\"" + chain.Id + "\"";

    private static string ResultType(Shape shape) =>
        shape.Terminal == TerminalKind.ToList ? "List<" + shape.At(shape.Operators.Count).Type + ">" : "int";

    private static string InnerSource(RootKind root) =>
        root == RootKind.Array ? "new int[] { x % 3, 2, 5 }" : "new List<int> { x % 3, 2, 5 }";
}
