using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class EmptySourceTerminalAllocationTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        @CALLS@

        static class Cost
        {
            public static void Pair(string name, Action<bool> generated, Action<bool> linq)
            {
                var (bytes, text) = Of(generated);
                var (expected, message) = Of(linq);
                Console.WriteLine(name + "|" + bytes + "|" + expected + "|" + text + "|" + message);
            }

            private static (long Bytes, string Text) Of(Action<bool> go)
            {
                var text = "answered";
                var least = long.MaxValue;
                for (var round = 0; round < 40; round++)
                {
                    Exception? link = null;
                    Exception? next = null;
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    try { go(true); }
                    catch (Exception raised) { link = raised; }
                    try { go(false); }
                    catch (Exception raised) { next = raised; }
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (round >= 20 && bytes < least) least = bytes;
                    text = Text(link) + " then " + Text(next);
                }

                return (least, text);
            }

            private static string Text(Exception? raised) =>
                raised is null ? "answered" : raised.GetType().Name + " " + raised.Message.ReplaceLineEndings(" ");
        }

        static class Pick
        {
            public static D Of<D>(bool fail, D value) => fail ? throw new InvalidOperationException("argument") : value;
        }

        @CHAINS@
        """;

    private static readonly Terminal[] Terminals =
    [
        new("Count", null),
        new("Count", "p"),
        new("Sum", null),
        new("Any", null),
        new("Any", "p"),
        new("All", "p"),
        new("First", null),
        new("First", "p"),
        new("FirstOrDefault", null),
        new("FirstOrDefault", "p"),
        new("Last", null),
        new("Last", "p"),
        new("LastOrDefault", null),
        new("LastOrDefault", "p"),
        new("Single", null),
        new("Single", "p"),
        new("SingleOrDefault", null),
        new("SingleOrDefault", "p"),
        new("ElementAt", "0"),
        new("ElementAtOrDefault", "0"),
        new("Contains", "v"),
        new("ToList", null),
        new("ToArray", null),
    ];

    private static readonly (string Name, string First, string Next)[] Sources =
    [
        ("empty then empty", "none", "none"),
        ("full then empty", "some", "none"),
        ("full then full", "some", "some"),
    ];

    [Theory]
    [InlineData(false, "-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData(false, "-p:Configuration=Debug", "-p:TieredCompilation=true")]
    [InlineData(true, "-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData(true, "-p:Configuration=Debug", "-p:TieredCompilation=true")]
    public void AThrowingArgumentOfAnyLinkOrTerminalThenTheNextCallCostsNoMoreThanSystemLinq(
        bool list,
        params string[] properties)
    {
        var (source, rows) = Source(list);

        var result = AllocationConsumer.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.NotEmpty(result.GeneratedFiles);
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.Equal(rows, lines.Length);
        Assert.All(lines, row => Assert.Equal(row[4], row[3]));
        var over = lines.Where(row => Bytes(row[1]) > Bytes(row[2])).Select(row => string.Join(' ', row.Take(3)));
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);

    private static (string Source, int Rows) Source(bool list)
    {
        var calls = new StringBuilder();
        var chains = new StringBuilder();
        var index = 0;
        var shapes =
            from generic in new[] { false, true }
            from terminal in Terminals
            from at in terminal.Argument is null ? new[] { 1, 2 } : new[] { 1, 2, 3 }
            from source in Sources
            select (generic, terminal, at, source);
        foreach (var (generic, terminal, at, source) in shapes)
        {
            var label = (generic ? "generic string " : "closed int ") + terminal.Name
                + (terminal.Argument is null ? string.Empty : "(" + terminal.Argument + ")")
                + " throws at " + at + " " + source.Name;
            calls.Append("S" + index + ".Run(\"" + label + "\");\n");
            chains.Append(Site(index++, list, generic, terminal, at, (source.First, source.Next)));
        }

        return (Program.Replace("@CALLS@", calls.ToString(), StringComparison.Ordinal)
            .Replace("@CHAINS@", chains.ToString(), StringComparison.Ordinal), index);
    }

    private static string Chain(Terminal terminal, int at, bool fluent)
    {
        var predicate = at == 1 ? "Pick.Of(fail, p)" : "p";
        var projection = terminal.Name == "Sum" ? "n" : "f";
        var selector = at == 2 ? "Pick.Of(fail, " + projection + ")" : projection;
        var argument = terminal.Argument is null ? string.Empty
            : at == 3 ? "Pick.Of(fail, " + terminal.Argument + ")"
            : terminal.Argument;
        if (fluent)
        {
            return "a.Where(" + predicate + ").Select(" + selector + ")." + terminal.Name + "(" + argument + ")";
        }

        var links = "Enumerable.Select(Enumerable.Where(a, " + predicate + "), " + selector + ")";
        return "Enumerable." + terminal.Name + "(" + links + (argument.Length == 0 ? string.Empty : ", " + argument)
            + ")";
    }

    private static string Site(
        int index,
        bool list,
        bool generic,
        Terminal terminal,
        int at,
        (string First, string Next) source)
    {
        var type = generic ? "T" : "int";
        var open = generic ? "<T>" : string.Empty;
        var element = generic ? "<string>" : string.Empty;
        var item = generic ? "string" : "int";
        var root = list ? "List<" + type + ">" : type + "[]";
        var parameters = "(" + root + " a, Func<" + type + ", bool> p, Func<" + type + ", " + type + "> f, Func<"
            + type + ", int> n, " + type + " v, bool fail)";
        var values = generic ? "\"a\", \"b\", \"c\"" : "1, 2, 3";
        var made = list
            ? "        var some = new List<" + item + "> { " + values + " };\n"
                + "        var none = new List<" + item + ">();\n"
            : "        var some = new " + item + "[] { " + values + " };\n"
                + "        var none = new " + item + "[0];\n";
        var value = generic ? "\"a\"" : "1";
        var count = generic ? "x => x.Length" : "x => x";
        var call = element + "(fail ? " + source.First + " : " + source.Next + ", p, f, n, " + value + ", fail)";
        return "static class S" + index + "\n{\n"
            + "    static void Fused" + open + parameters + " =>\n        _ = " + Chain(terminal, at, true) + ";\n\n"
            + "    static void Linq" + open + parameters + " =>\n        _ = " + Chain(terminal, at, false) + ";\n\n"
            + "    public static void Run(string name)\n    {\n" + made
            + "        Func<" + item + ", bool> p = x => true;\n"
            + "        Func<" + item + ", " + item + "> f = x => x;\n"
            + "        Func<" + item + ", int> n = " + count + ";\n"
            + "        Cost.Pair(name, fail => Fused" + call + ",\n            fail => Linq" + call + ");\n"
            + "    }\n}\n";
    }

    private sealed record Terminal(string Name, string? Argument);
}
