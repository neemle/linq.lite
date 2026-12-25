using LinqLite.Oracle;
using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

// Writes a shape as a generic method; the inner chain of a nested shape is a method of its own.
internal static class ChainWriter
{
    private const string Outer = "Run";

    private const string Within = "Within";

    public static Cell CellOf(Shape shape) => new(
        shape.Terminal.ToString(),
        new CellShape(shape.Root.ToString(), ChainLayout.Generic));

    public static CorpusChain Write(Shape shape)
    {
        if (shape.Inner is not { } nested)
        {
            var text = new CorpusText(shape, string.Empty);
            var method = Method(Outer, "void", text.Generics, text.Parameters, "_ = " + text.Expression + ";");
            return new CorpusChain(shape.Key, [new CorpusMethod(Outer, method, CellOf(shape))], text.Rejected);
        }

        var inner = new CorpusText(nested, "Inner");
        var outer = new CorpusText(shape, string.Empty, Within + "(" + inner.Names + ")");
        var within = Method(
            Within, "bool", inner.Generics, inner.Parameters, "_ = " + inner.Expression + ";", "return true;");
        var run = Method(
            Outer,
            "void",
            outer.Generics.Concat(inner.Generics),
            outer.Parameters.Concat(inner.Parameters),
            "_ = " + outer.Expression + ";");
        return new CorpusChain(
            shape.Key,
            [new CorpusMethod(Outer, run, CellOf(shape)), new CorpusMethod(Within, within, CellOf(nested))],
            outer.Rejected || inner.Rejected);
    }

    private static string Method(
        string name,
        string result,
        IEnumerable<string> generics,
        IEnumerable<string> parameters,
        params string[] statements) =>
        "    public static " + result + " " + name + "<" + string.Join(", ", generics) + ">("
            + string.Join(", ", parameters) + ")\n    {\n"
            + string.Concat(statements.Select(statement => "        " + statement + "\n")) + "    }\n";
}
