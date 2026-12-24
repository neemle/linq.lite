using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class EmptyArrayBehaviourTests
{
    private static readonly string[] Layouts =
    [
        ".Where(p)",
        ".Select(f)",
        ".Select(f).Where(p)",
        ".Where(p).Select(f)",
        ".Select(f).Select(f)",
        ".Where(p).Select(f).Where(p)",
        ".Select(f).Select(f).Select(f).Where(p)",
    ];

    private static readonly string[] Terminals =
    [
        ".Count()", ".Count(p)", ".Any()", ".Any(p)", ".All(p)", ".First()", ".First(p)", ".FirstOrDefault()",
        ".FirstOrDefault(p)", ".Last()", ".Last(p)", ".LastOrDefault()", ".LastOrDefault(p)", ".Single()",
        ".Single(p)", ".SingleOrDefault()", ".SingleOrDefault(p)", ".ElementAt(0)", ".ElementAt(-1)",
        ".ElementAtOrDefault(0)", ".ElementAtOrDefault(-1)", ".Contains(v)", ".ToList()",
    ];

    private static readonly string[] NullLinks =
    [
        "a.Where((Func<T, bool>)null!)",
        "a.Select((Func<T, T>)null!)",
        "a.Select(f).Where((Func<T, bool>)null!)",
        "a.Where(p).Select((Func<T, T>)null!)",
        "a.Select(f).Select((Func<T, T>)null!)",
        "a.Where(p).Select(f).Where((Func<T, bool>)null!)",
        "a.Select(f).Select(f).Select((Func<T, T>)null!)",
        "a.Where(p).Count((Func<T, bool>)null!)",
        "a.Select(f).Any((Func<T, bool>)null!)",
        "a.Select(f).Select(f).All((Func<T, bool>)null!)",
        "a.Where(p).First((Func<T, bool>)null!)",
        "a.Select(f).Last((Func<T, bool>)null!)",
        "a.Select(f).Select(f).Single((Func<T, bool>)null!)",
        "a.Where(p).FirstOrDefault((Func<T, bool>)null!)",
        "a.Select(f).LastOrDefault((Func<T, bool>)null!)",
        "a.Select(f).SingleOrDefault((Func<T, bool>)null!)",
        "((T[])null!).Where(p)",
        "((T[])null!).Where((Func<T, bool>)null!)",
        "((T[])null!).Select((Func<T, T>)null!)",
        "a.Where(p).Where(p).Select(f).Select(f).ToList().Count",
    ];

    private static string Program()
    {
        var closed = new StringBuilder();
        var generic = new StringBuilder("static class G\n{\n");
        var calls = new StringBuilder();
        var index = 0;
        foreach (var layout in Layouts)
        {
            foreach (var terminal in Terminals)
            {
                var chain = "a" + layout + terminal;
                var direct = "none" + layout + terminal.Replace("(v)", "(0)");
                closed.Append("Show(\"closed " + layout + terminal + "\", () => (object?)(" + direct + "));\n");
                generic.Append("    public static object? M" + index
                    + "<T>(T[] a, Func<T, T> f, Func<T, bool> p, T v) =>\n        " + chain + ";\n\n");
                calls.Append("Show(\"generic int " + layout + terminal + "\", () => G.M" + index
                    + "(none, f, p, 0));\n");
                calls.Append("Show(\"generic string " + layout + terminal + "\", () => G.M" + index
                    + "(noText, g, q, \"a\"));\n");
                calls.Append("Show(\"generic tuple " + layout + terminal + "\", () => G.M" + index
                    + "(noPairs, h, r, (1, \"a\")));\n");
                index++;
            }
        }

        foreach (var link in NullLinks)
        {
            generic.Append("    public static object? N" + index + "<T>(T[] a, Func<T, T> f, Func<T, bool> p) =>\n"
                + "        " + link + ";\n\n");
            calls.Append("Show(\"null " + index + "\", () => G.N" + index + "(none, f, p));\n");
            calls.Append("Show(\"null string " + index + "\", () => G.N" + index + "(noText, g, q));\n");
            index++;
        }

        return Head + closed + calls + "\n" + Support + generic.Append("}\n");
    }

    private const string Head = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var none = new int[0];
        var noText = new string[0];
        var noPairs = new (int A, string B)[0];
        Func<int, int> f = x => x + 1;
        Func<int, bool> p = x => x > 0;
        Func<string, string> g = x => x + "b";
        Func<string, bool> q = x => x.Length > 0;
        Func<(int A, string B), (int A, string B)> h = x => x;
        Func<(int A, string B), bool> r = x => true;
        Show("same array where", () => ReferenceEquals(none.Where(p), none.Where(p)));
        Show("same array select", () => ReferenceEquals(none.Select(f), Array.Empty<int>()));
        Show("same text select", () => ReferenceEquals(noText.Select(g), Array.Empty<string>()));
        Show("same tuple where", () => ReferenceEquals(noPairs.Where(r), Array.Empty<(int A, string B)>()));
        IEnumerable<int> held = new int[0];
        Show("held in a variable", () => held.Where(p).Select(f).Count());
        Show("list where", () => new List<int>().Where(p).Select(f).Count());

        """;

    private const string Support = """
        static void Show(string label, Func<object?> go)
        {
            try
            {
                var value = go();
                Console.WriteLine(label + " = " + (value is System.Collections.IEnumerable and not string
                    ? "[" + string.Join(",", ((System.Collections.IEnumerable)value).Cast<object>()) + "]"
                    : value));
            }
            catch (Exception e)
            {
                Console.WriteLine(label + " ! " + e.GetType().FullName + " | " + (e as ArgumentException)?.ParamName
                    + " | " + e.Message);
            }
        }

        """;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryTerminalOverAnEmptyArrayAnswersAndRaisesAsSystemLinqDoesInBothResourceModes(bool resourceKeys)
    {
        var mode = "-p:UseSystemResourceKeys=" + (resourceKeys ? "true" : "false");
        var program = Program();

        var classic = ConsumerBuild.Run(program, mode, "-p:LinqLiteEnabled=false");
        var generated = ConsumerBuild.Run(program, mode, "-p:LinqLiteEnabled=true");

        Assert.True(classic.ExitCode == 0, classic.BuildLog + classic.Output);
        Assert.True(generated.ExitCode == 0, generated.BuildLog + generated.Output);
        Assert.Empty(classic.GeneratedFiles);
        Assert.NotEmpty(generated.GeneratedFiles);
        Assert.Equal(Compared(classic.Output, resourceKeys), Compared(generated.Output, resourceKeys));
        var lines = generated.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Contains(lines, line => line.StartsWith("same array select = True", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.StartsWith("same tuple where = True", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains("ArgumentNullException | predicate", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains("ArgumentNullException | selector", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains("ArgumentNullException | source", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains("ArgumentOutOfRangeException | index", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains("InvalidOperationException", StringComparison.Ordinal));
    }

    private static IEnumerable<string> Compared(string output, bool resourceKeys) => output
        .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
        .Select(line => resourceKeys && Raised(line)
            ? line[..line.LastIndexOf(" | ", StringComparison.Ordinal)]
            : line);

    private static bool Raised(string line) =>
        line.Contains("! System.InvalidOperationException", StringComparison.Ordinal)
        || line.Contains("! System.ArgumentOutOfRangeException", StringComparison.Ordinal);
}
