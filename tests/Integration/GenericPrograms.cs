namespace LinqLite.Integration.Tests;

internal static class GenericPrograms
{
    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    private const string Counter = """
        static class Calls
        {
            public static int N;

            public static readonly string[] Names = ["u", "vv", "www"];

            public static R Tick<R>(R value)
            {
                N++;
                return value;
            }
        }
        """;

    public static string Output(GenericShape shape, GenericElement element, bool overList, int length) =>
        Header + element.Declaration(overList, length) + "\n"
        + Delegates(element, shape) + "\n"
        + Print(shape, element, "G.Run" + element.Arguments(shape) + "(a, p, g, i, r" + Extra(shape) + ")")
        + "Console.WriteLine(\"calls \" + Calls.N);\n"
        + Print(shape, element, "G.Run" + element.Arguments(shape) + "(a, p, g, i, r" + Extra(shape) + ")")
        + "Console.WriteLine(\"calls \" + Calls.N);\n\n"
        + Method(shape, overList) + "\n" + Counter + "\n" + element.Declarations;

    public static string Allocation(GenericShape shape, GenericElement element, bool overList, bool generic)
    {
        var arguments = generic ? element.Arguments(shape) : string.Empty;
        var call = "G.Run" + arguments + "(a, p, g, i, r" + Extra(shape) + ");";
        return Header + element.Declaration(overList, 20) + "\n"
            + Delegates(element, shape) + "\n"
            + "for (var n = 0; n < 500; n++) " + call + "\n"
            + MeasureLoop(call)
            + Method(shape, overList, generic ? null : element) + "\n" + Counter + "\n" + element.Declarations;
    }

    public static string MeasureLoop(string call) =>
        "long worst = long.MaxValue;\nlong total = long.MaxValue;\nvar clean = 0;\n"
        + "for (var attempt = 0; attempt < 200 && clean < 5; attempt++)\n{\n"
        + "    var collections = GC.CollectionCount(0);\n"
        + "    long passWorst = 0;\n    long passTotal = 0;\n"
        + "    for (var n = 0; n < 400; n++)\n    {\n"
        + "        var before = GC.GetAllocatedBytesForCurrentThread();\n"
        + "        " + call + "\n"
        + "        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;\n"
        + "        passTotal += bytes;\n"
        + "        if (bytes > passWorst) passWorst = bytes;\n"
        + "    }\n"
        + "    if (GC.CollectionCount(0) != collections) continue;\n"
        + "    clean++;\n"
        + "    if (passTotal < total) total = passTotal;\n"
        + "    if (passWorst < worst) worst = passWorst;\n"
        + "}\n"
        + "Console.WriteLine(worst + \" \" + total + \" \" + clean);\n\n";

    public static string Method(GenericShape shape, bool overList, GenericElement? control = null)
    {
        var element = control?.Type ?? "E";
        var text = "static class G\n{\n    public static " + shape.Result + " Run"
            + (control is null ? shape.TypeParameters : string.Empty) + "("
            + (overList ? "List<@E>" : "@E[]") + " a, " + shape.Parameters + ")\n"
            + "        => " + shape.Chain + "." + shape.Terminal + "(" + shape.Argument + ");\n}\n";
        var other = control is null ? "U" : "string";
        return text.Replace("@E", element, StringComparison.Ordinal).Replace("@U", other, StringComparison.Ordinal);
    }

    private static string Delegates(GenericElement element, GenericShape shape) =>
        "Func<" + element.Type + ", bool> p = " + element.Predicate + ";\n"
        + "Func<" + element.Type + ", " + element.Type + "> g = " + element.Same + ";\n"
        + "Func<" + element.Type + ", int> i = " + element.ToInt + ";\n"
        + "Func<int, bool> r = x => Calls.Tick((x & 2) == 0);\n"
        + (shape.Second
            ? "Func<" + element.Type + ", string> h = " + element.ToOther + ";\n"
                + "Func<string, int> k = s => Calls.Tick(s.Length);\n"
                + "Func<string, bool> q = s => Calls.Tick(s.Length > 1);\n"
            : string.Empty);

    private static string Extra(GenericShape shape) => shape.Second ? ", h, k, q" : string.Empty;

    private static string Print(GenericShape shape, GenericElement element, string call) =>
        shape.IsList
            ? "Console.WriteLine(string.Join(\",\", " + call + "));\n"
            : "Console.WriteLine(" + call + ");\n";
}
