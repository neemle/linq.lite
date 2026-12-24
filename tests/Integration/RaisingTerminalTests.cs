using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RaisingTerminalTests
{
    private const string Head = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var raised = 0;
        var probing = Environment.CurrentManagedThreadId;
        AppDomain.CurrentDomain.FirstChanceException += (_, _) =>
        {
            if (Environment.CurrentManagedThreadId == probing) raised++;
        };

        Func<int, bool> w = x => { Trace.Text += "w" + x + " "; return Trace.Keep; };
        Func<int, int> s = x => { Trace.Text += "s" + x + " "; return x; };
        Func<int, bool> q = x => { Trace.Text += "q" + x + " "; return Trace.Keep; };
        Func<string, bool> tw = x => { Trace.Text += "w" + x + " "; return Trace.Keep; };
        Func<string, string> ts = x => { Trace.Text += "s" + x + " "; return x; };
        Func<string, bool> tq = x => { Trace.Text += "q" + x + " "; return Trace.Keep; };
        var numbers = new[] { new int[0], new[] { 1, 2, 3 } };
        var texts = new[] { new string[0], new[] { "a", "b", "c" } };

        """;

    private const string Support = """
        void Show(string label, Func<object?> go)
        {
            foreach (var keep in new[] { true, false })
            {
                Trace.Keep = keep;
                Trace.Text = "";
                raised = 0;
                var line = label + " " + keep;
                try
                {
                    var value = go();
                    line += "|answered " + value + "||" + Trace.Text + "|" + raised + "|";
                }
                catch (Exception e)
                {
                    var thrown = raised;
                    line += "|" + e.GetType().Name + "|" + (e as ArgumentException)?.ParamName + "|" + Trace.Text + "|"
                        + thrown + "|" + e.Message;
                }

                Console.WriteLine(line);
            }
        }

        static class Trace
        {
            public static string Text = "";
            public static bool Keep;

            public static T Note<T>(string label, T value)
            {
                Text += label + " ";
                return value;
            }
        }

        """;

    private static readonly string[] Layouts =
    [
        ".Where(Trace.Note(\"W\", w))",
        ".Select(Trace.Note(\"S\", s))",
        ".Where(Trace.Note(\"W\", w)).Select(Trace.Note(\"S\", s))",
        ".Select(Trace.Note(\"S\", s)).Where(Trace.Note(\"W\", w))",
        ".Where(w).Select(s).Where(w).Select(s)",
    ];

    private static readonly string[] Terminals =
    [
        "First()", "First(Trace.Note(\"Q\", q))", "Last()", "Last(Trace.Note(\"Q\", q))", "Single()",
        "Single(Trace.Note(\"Q\", q))", "SingleOrDefault()", "SingleOrDefault(Trace.Note(\"Q\", q))",
        "ElementAt(Trace.Note(\"I\", 0))", "ElementAt(Trace.Note(\"I\", -1))", "ElementAt(Trace.Note(\"I\", 9))",
    ];

    private static readonly string[] Missing =
    [
        "a.Where(w).First((Func<T, bool>)null!)",
        "a.Select(s).Last((Func<T, bool>)null!)",
        "a.Where(w).Select(s).Single((Func<T, bool>)null!)",
        "a.Select(s).Where(w).SingleOrDefault((Func<T, bool>)null!)",
        "a.Where((Func<T, bool>)null!).First()",
        "a.Select((Func<T, T>)null!).Single(Trace.Note(\"Q\", q))",
        "a.Where(w).Select((Func<T, T>)null!).Last((Func<T, bool>)null!)",
        "a.Select(s).Where((Func<T, bool>)null!).ElementAt(Trace.Note(\"I\", 0))",
        "((T[])null!).Where(w).First((Func<T, bool>)null!)",
        "((T[])null!).Select(s).ElementAt(0)",
    ];

    [Fact]
    public void EveryRaiseIsThatOfSystemLinqWithOneExceptionAndAFixedText()
    {
        var program = Program();

        var classic = Lines(program, resourceKeys: false, enabled: false);
        var generated = Lines(program, resourceKeys: false, enabled: true);
        var classicKeys = Lines(program, resourceKeys: true, enabled: false);
        var generatedKeys = Lines(program, resourceKeys: true, enabled: true);

        Assert.Equal(Columns(classic, 0, 1, 2, 3, 5), Columns(generated, 0, 1, 2, 3, 5));
        Assert.Equal(Columns(classicKeys, 0, 1, 2, 3), Columns(generatedKeys, 0, 1, 2, 3));
        Assert.Equal(generated.Count, generatedKeys.Count);
        var thrown = generated.Zip(generatedKeys).Where(pair => pair.First[1] == "InvalidOperationException").ToList();
        Assert.NotEmpty(thrown);
        Assert.All(thrown, pair => Assert.Equal(pair.First[5], pair.Second[5]));
        Assert.Equal(4, thrown.Select(pair => pair.First[5]).Distinct().Count());
        var outside = generatedKeys.Where(line => line[0].Contains(" empty array ", StringComparison.Ordinal)
            && line[1] == "ArgumentOutOfRangeException").ToList();
        Assert.NotEmpty(outside);
        Assert.All(outside, line => Assert.StartsWith("Index was out of range. ", line[5], StringComparison.Ordinal));
        var raising = generated.Concat(generatedKeys)
            .Where(line => line[1].EndsWith("Exception", StringComparison.Ordinal))
            .ToList();
        Assert.All(raising, line => Assert.Equal("1", line[4]));
        Assert.All(raising, line => Assert.NotEmpty(line[5]));
    }

    private static IEnumerable<string> Columns(List<string[]> lines, params int[] columns) =>
        lines.Select(line => string.Join('|', columns.Select(column => line[column])));

    private static List<string[]> Lines(string program, bool resourceKeys, bool enabled)
    {
        var result = ConsumerBuild.Run(
            program,
            "-p:UseSystemResourceKeys=" + (resourceKeys ? "true" : "false"),
            "-p:LinqLiteEnabled=" + (enabled ? "true" : "false"));

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.Equal(enabled, result.GeneratedFiles.Count > 0);
        return result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToList();
    }

    private static string Program()
    {
        var calls = new StringBuilder();
        var closed = new StringBuilder("static class C\n{\n");
        var generic = new StringBuilder("static class G\n{\n");
        var index = 0;
        foreach (var list in new[] { false, true })
        {
            foreach (var chain in Layouts.SelectMany(layout => Terminals.Select(terminal => layout + "." + terminal)))
            {
                Add(calls, closed, generic, index++, list, "a" + chain);
            }
        }

        foreach (var chain in Missing)
        {
            Add(calls, closed, generic, index++, false, chain);
        }

        return Head + calls + "\n" + Support + closed + "}\n\n" + generic + "}\n";
    }

    private static void Add(
        StringBuilder calls,
        StringBuilder closed,
        StringBuilder generic,
        int index,
        bool list,
        string chain)
    {
        var root = list ? "List<T>" : "T[]";
        var label = (list ? "list " : "array ") + chain.Replace("\"", "'", StringComparison.Ordinal);
        var parameters = "(" + root + " a, Func<T, bool> w, Func<T, T> s, Func<T, bool> q) =>\n        " + chain
            + ";\n\n";
        closed.Append("    public static object? M" + index
            + parameters.Replace("<T, T>", "<int, int>", StringComparison.Ordinal)
                .Replace("<T, bool>", "<int, bool>", StringComparison.Ordinal)
                .Replace("T[]", "int[]", StringComparison.Ordinal)
                .Replace("List<T>", "List<int>", StringComparison.Ordinal));
        generic.Append("    public static object? M" + index + "<T>" + parameters);
        foreach (var (size, at) in new[] { ("empty ", 0), ("full ", 1) })
        {
            var input = list ? "new(numbers[" + at + "])" : "numbers[" + at + "]";
            var text = list ? "new(texts[" + at + "])" : "texts[" + at + "]";
            var name = size + label;
            calls.Append("Show(\"closed " + name + "\", () => C.M" + index + "(" + input + ", w, s, q));\n");
            calls.Append("Show(\"int " + name + "\", () => G.M" + index + "(" + input + ", w, s, q));\n");
            calls.Append("Show(\"string " + name + "\", () => G.M" + index + "(" + text + ", tw, ts, tq));\n");
        }
    }
}
