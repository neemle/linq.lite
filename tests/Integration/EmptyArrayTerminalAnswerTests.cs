using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class EmptyArrayTerminalAnswerTests
{
    private static readonly string[] Plain =
    [
        "Count()", "Any()", "FirstOrDefault()", "LastOrDefault()", "SingleOrDefault()",
        "ElementAtOrDefault(Trace.Note(\"i\", 0))", "ElementAtOrDefault(Trace.Note(\"i\", -1))",
        "Contains(Trace.Note(\"v\", v))", "ToList()",
    ];

    private static readonly string[] Predicated =
    [
        "Count", "Any", "All", "FirstOrDefault", "LastOrDefault", "SingleOrDefault",
    ];

    private static readonly string[] Layouts =
    [
        ".Where(Trace.Note(\"w\", p))",
        ".Where(Trace.Note(\"w\", p)).Where(p)",
        ".Select(Trace.Note(\"s\", f))",
        ".Select(Trace.Note(\"s\", f)).Where(p)",
    ];

    [Fact]
    public void AnEmptyArrayAnswersEveryTerminalThatCannotThrowAsSystemLinqDoesWithNoLambdaCall()
    {
        var methods = new StringBuilder("static class G\n{\n");
        var calls = new StringBuilder();
        var index = 0;
        var links = 0;
        foreach (var layout in Layouts)
        {
            foreach (var terminal in Plain)
            {
                var chain = layout + "." + terminal;
                AddMethod(methods, index, chain);
                AddCalls(calls, index, chain, "Any");
                links += Parity.Links("a" + chain);
                index++;
            }

            foreach (var method in Predicated)
            {
                var chain = layout + "." + method + "(Trace.Note(\"c\", c!))";
                AddMethod(methods, index, chain);
                AddCalls(calls, index, chain, "Any");
                AddCalls(calls, index, chain, "Absent");
                links += Parity.Links("a" + chain);
                index++;
            }
        }

        methods.Append("    public static object? Sum(int[] a) =>\n"
            + "        a.Where(Trace.Note(\"w\", Ints.Any)).Sum();\n}\n");
        calls.Append("Trace.Show(\"sum\", () => G.Sum(Ints.Empty));\n"
            + "var first = Ints.Empty.Where(Ints.Any).ToList();\n"
            + "var second = Ints.Empty.Where(Ints.Any).ToList();\n"
            + "Console.WriteLine(\"lists \" + ReferenceEquals(first, second) + \" \" + first.Capacity);\n");
        links += Parity.Links("a.Where(p).Sum()") + 2 * Parity.Links("a.Where(p).ToList()");

        var run = Parity.Intercepted("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
            + calls + "\n" + Support + methods);

        Assert.Equal(links, Parity.InterceptorCount(run));
        var rejected = run.Output.Split('\n').Count(
            line => line.Contains("ArgumentNullException predicate", StringComparison.Ordinal));
        Assert.Equal(Layouts.Length * Predicated.Length * 3, rejected);
        Assert.DoesNotContain("LAMBDA", run.Output, StringComparison.Ordinal);
        Assert.Contains("lists False 0", run.Output, StringComparison.Ordinal);
    }

    private static void AddMethod(StringBuilder methods, int index, string chain) =>
        methods.Append("    public static object? M" + index
            + "<T>(T[] a, Func<T, T> f, Func<T, bool> p, Func<T, bool>? c, T v) =>\n        a" + chain + ";\n\n");

    private static void AddCalls(StringBuilder calls, int index, string chain, string predicate)
    {
        var label = predicate + " " + chain.Replace("\"", "'", StringComparison.Ordinal);
        foreach (var element in new[] { "Ints", "Texts", "Pairs" })
        {
            calls.Append("Trace.Show(\"" + element + " " + label + "\", () => G.M" + index + "(" + element + ".Empty, "
                + element + ".Same, " + element + ".Any, " + element + "." + predicate + ", " + element + ".Value));\n");
        }
    }

    private const string Support = """
        static class Ints
        {
            public static readonly int[] Empty = new int[0];
            public static readonly Func<int, int> Same = x => { Trace.Text += "LAMBDA"; return x; };
            public static readonly Func<int, bool> Any = x => { Trace.Text += "LAMBDA"; return true; };
            public static readonly Func<int, bool>? Absent = null;
            public const int Value = 3;
        }

        static class Texts
        {
            public static readonly string[] Empty = new string[0];
            public static readonly Func<string, string> Same = x => { Trace.Text += "LAMBDA"; return x; };
            public static readonly Func<string, bool> Any = x => { Trace.Text += "LAMBDA"; return true; };
            public static readonly Func<string, bool>? Absent = null;
            public const string Value = "a";
        }

        static class Pairs
        {
            public static readonly (int, string)[] Empty = new (int, string)[0];
            public static readonly Func<(int, string), (int, string)> Same = x => { Trace.Text += "LAMBDA"; return x; };
            public static readonly Func<(int, string), bool> Any = x => { Trace.Text += "LAMBDA"; return true; };
            public static readonly Func<(int, string), bool>? Absent = null;
            public static readonly (int, string) Value = (1, "a");
        }

        static class Trace
        {
            public static string Text = "";

            public static T Note<T>(string label, T value)
            {
                Text += label + " ";
                return value;
            }

            public static void Show(string label, Func<object?> go)
            {
                Text = "";
                try
                {
                    var value = go();
                    Console.WriteLine(label + " = " + (value is null ? "null" : value.GetType().Name + " "
                        + (value is System.Collections.ICollection items ? items.Count : value)) + " after " + Text);
                }
                catch (ArgumentException e)
                {
                    Console.WriteLine(label + " ! " + e.GetType().Name + " " + e.ParamName + " after " + Text);
                }
            }
        }

        """;
}
