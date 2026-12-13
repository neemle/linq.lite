using System.Text;

namespace LinqLite.Integration.Tests;

internal static class CallShapePrograms
{
    public const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    public const string Silent = """
        static class T
        {
            public static bool P(int x) => x % 2 == 1;
            public static bool Q(int x) => x > 1;
            public static int F(int x) => x * 3;
        }
        """;

    private const string Delegates = "Func<int, bool> pp = x => T.P(x);\nFunc<int, int> ff = x => T.F(x);\n";

    private const string Calls =
        "Console.WriteLine(probe.Run(a, pp, ff, 0));\nConsole.WriteLine(probe.Run(a, pp, ff, 0));\n\n";

    public static string Chain(CallShape shape, string root, string operators)
    {
        var text = new StringBuilder(root);
        foreach (var op in operators)
        {
            text.Append(op == 'W' ? ".Where(" + shape.Where + ")" : ".Select(" + shape.Select + ")");
        }

        return text.ToString();
    }

    public static string Output(CallShape shape, bool overList, string terminal, int length) =>
        Header + Declaration(overList, length) + "\nvar probe = new Probe(0);\n" + Delegates + Calls
        + ProbeClass(shape, overList, terminal) + "\n" + ChainPrograms.Tracing;

    public const int AllocationElements = 20;

    public const int AllocationCalls = 2000;

    public static string Allocation(CallShape shape, bool overList, string terminal) =>
        Header + Declaration(overList, AllocationElements) + "\nvar probe = new Probe(0);\n" + Delegates
        + "for (var i = 0; i < 500; i++) probe.Run(a, pp, ff, 0);\n"
        + "long worst = 0;\nlong total = 0;\n"
        + "for (var i = 0; i < " + AllocationCalls + "; i++)\n{\n"
        + "    var before = GC.GetAllocatedBytesForCurrentThread();\n"
        + "    probe.Run(a, pp, ff, 0);\n"
        + "    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;\n"
        + "    total += bytes;\n"
        + "    if (bytes > worst) worst = bytes;\n"
        + "}\n"
        + "Console.WriteLine(worst + \" \" + total);\n\n"
        + ProbeClass(shape, overList, terminal) + "\n" + Silent;

    public static string Setup(CallShape shape) =>
        Delegates + "var bias = args.Length;\n" + Indented(shape.Prelude, string.Empty) + "\n";

    public static string Declaration(bool overList, int length) =>
        (overList ? "List<int> a = new() { " : "int[] a = { ") + string.Join(", ", Enumerable.Range(1, length)) + " };";

    private static string ProbeClass(CallShape shape, bool overList, string terminal) =>
        "sealed class Probe\n{\n"
        + "    public Probe(int bias)\n    {\n        Bias = bias;\n    }\n\n"
        + "    public int Bias { get; }\n\n"
        + (shape.Members.Length > 0 ? Indented(shape.Members, "    ") + "\n\n" : string.Empty)
        + "    public int Run(" + (overList ? "List<int>" : "int[]")
        + " a, Func<int, bool> pp, Func<int, int> ff, int bias)\n"
        + "    {\n"
        + (shape.Prelude.Length > 0 ? Indented(shape.Prelude, "        ") + "\n" : string.Empty)
        + "        return " + Returned(Chain(shape, "a", "WS") + TerminalCall(shape, terminal), terminal) + ";\n"
        + "    }\n}\n";

    public static string LinkName(string terminal) =>
        terminal.EndsWith("Predicate", StringComparison.Ordinal) ? terminal[..^"Predicate".Length] : terminal;

    private static string Returned(string call, string terminal) =>
        terminal is "AnyPredicate" or "AllPredicate" ? "(" + call + ") ? 1 : 0" : call;

    private static string TerminalCall(CallShape shape, string terminal) =>
        "." + LinkName(terminal) + "(" + (LinkName(terminal) == terminal ? string.Empty : shape.Where) + ")";

    private static string Indented(string text, string indent) =>
        string.Join("\n", text.Split('\n').Select(line => line.Length == 0 ? line : indent + line));
}
