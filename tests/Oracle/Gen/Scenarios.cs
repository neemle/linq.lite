using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class Scenarios
{
    private const string Reenter = "depth <= 0 || Trace.Touch(H(depth - 1)) == 0";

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
        var id = Quote(chain);
        return Head(name, chain) + "        var outcomes = new List<string>();\n"
            + "        " + ChainText.RootType(chain) + " source = " + ChainText.Root(chain) + ";\n"
            + "        for (var round = 0; round < 2; round++)\n        {\n            try\n            {\n"
            + "                var result = " + ChainText.Expression(chain) + ";\n"
            + "                outcomes.Add(Trace.Show(result));\n"
            + "            }\n            catch (Exception e)\n            {\n                outcomes.Add(Trace.Failure(e));\n            }\n\n"
            + "            Trace.Disarm();\n        }\n\n"
            + "        return Trace.Record(" + id + ", string.Join(\"|\", outcomes));\n    }\n";
    }

    public static string Nested(string name, ChainSpec chain)
    {
        var inner = chain.Shape.Inner!;
        var helper = "H" + name[1..];
        var innerSource = ChainText.RootType(inner.Root, Domain.Int) + " source = " + InnerSource(inner.Root) + ";\n";
        var innerBody = "    private static " + ResultType(inner) + " " + helper + "(int x)\n    {\n        " + innerSource
            + "        return " + ChainText.Expression(inner, null, "source", "N", ExpressionOptions.None) + ";\n    }\n\n";
        var options = new ExpressionOptions("Trace.Touch(" + helper + "(x)) == 0", null);
        return innerBody + Outer(name, chain, options);
    }

    public static string Recursive(string name, ChainSpec chain) => Recursion(name, chain, new ExpressionOptions(Reenter.Replace("H(", "H" + name[1..] + "(", StringComparison.Ordinal), null));

    public static string Configuring(string name, ChainSpec chain) => Recursion(name, chain, new ExpressionOptions(null, Reenter.Replace("H(", "H" + name[1..] + "(", StringComparison.Ordinal)));

    private static string Recursion(string name, ChainSpec chain, ExpressionOptions options)
    {
        var helper = "H" + name[1..];
        var id = Quote(chain);
        return "    private static " + ResultType(chain.Shape) + " " + helper + "(int depth)\n    {\n"
            + "        " + ChainText.RootType(chain) + " source = " + ChainText.Root(chain) + ";\n"
            + "        return " + ChainText.Expression(chain.Shape, chain.Entry.NullLambda, "source", string.Empty, options) + ";\n    }\n\n"
            + Head(name, chain) + "        var outcomes = new List<string>();\n"
            + "        for (var round = 0; round < 2; round++)\n        {\n            try\n            {\n"
            + "                var result = " + helper + "(2);\n"
            + "                outcomes.Add(Trace.Show(result));\n"
            + "            }\n            catch (Exception e)\n            {\n                outcomes.Add(Trace.Failure(e));\n            }\n\n"
            + "            Trace.Disarm();\n        }\n\n"
            + "        return Trace.Record(" + id + ", string.Join(\"|\", outcomes));\n    }\n";
    }

    private static string Outer(string name, ChainSpec chain, ExpressionOptions options)
    {
        var id = Quote(chain);
        return Head(name, chain) + "        try\n        {\n"
            + "            " + ChainText.RootType(chain) + " source = " + ChainText.Root(chain) + ";\n"
            + "            var result = " + ChainText.Expression(chain.Shape, chain.Entry.NullLambda, "source", string.Empty, options) + ";\n"
            + "            return Trace.Record(" + id + ", Trace.Show(result));\n"
            + Catch(id);
    }

    private static string Head(string name, ChainSpec chain) =>
        "    private static string " + name + "()\n    {\n        Trace.Reset(" + chain.Entry.Arming + ");\n";

    private static string Catch(string id) =>
        "        }\n        catch (Exception e)\n        {\n            return Trace.Record(" + id + ", Trace.Failure(e));\n        }\n    }\n";

    private static string Quote(ChainSpec chain) => "\"" + chain.Id + "\"";

    private static string ResultType(Shape shape) =>
        shape.Terminal == TerminalKind.ToList ? "List<" + shape.At(shape.Operators.Count).Type + ">" : "int";

    private static string InnerSource(RootKind root) => root == RootKind.Array ? "new int[] { x % 3, 2, 5 }" : "new List<int> { x % 3, 2, 5 }";
}
