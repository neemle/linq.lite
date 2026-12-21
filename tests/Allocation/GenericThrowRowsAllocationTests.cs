using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericThrowRowsAllocationTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Runtime.CompilerServices;

        @CALLS@

        static class Cost
        {
            public static void Compare(string name, Action generated, Action linq)
            {
                var (bytes, text) = Of(generated);
                var (expected, message) = Of(linq);
                Console.WriteLine(name + "|" + bytes + "|" + expected + "|" + text + "|" + message);
            }

            private static (long Bytes, string Text) Of(Action go)
            {
                var text = "answered";
                var least = long.MaxValue;
                for (var round = 0; round < 40; round++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    Exception? caught = null;
                    try { go(); }
                    catch (Exception raised) { caught = raised; }
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (round >= 20 && bytes < least) least = bytes;
                    if (caught is not null) text = caught.GetType().Name + " " + caught.Message;
                }

                return (least, text);
            }
        }

        sealed class Bomb : IEquatable<Bomb>
        {
            public bool Equals(Bomb? other) => throw new InvalidOperationException("equals");
        }

        @CHAINS@
        """;

    private static readonly (string Name, string[] Steps)[] Layouts =
    [
        ("select-where", ["S1", "W1"]),
        ("select-select", ["S1", "S2"]),
        ("select-select-select", ["S1", "S2", "S3"]),
        ("select-where-select", ["S1", "W1", "S2"]),
        ("where-select-select", ["W1", "S1", "S2"]),
        ("select-select-where", ["S1", "S2", "W1"]),
        ("where-select-where", ["W1", "S1", "W2"]),
    ];

    private static readonly (string Name, string Argument)[] Terminals =
    [
        ("Count", string.Empty),
        ("Count", "q"),
        ("Any", string.Empty),
        ("Any", "q"),
        ("All", "q"),
        ("First", string.Empty),
        ("First", "q"),
        ("FirstOrDefault", string.Empty),
        ("Last", string.Empty),
        ("Last", "q"),
        ("Single", string.Empty),
        ("Single", "q"),
        ("ElementAt", "1"),
        ("ElementAtOrDefault", "1"),
        ("ToList", string.Empty),
        ("Contains", "value"),
    ];

    private static readonly string[] Slots = ["f1", "f2", "f3", "p1", "p2", "q", "equals"];

    [Theory]
    [InlineData("Contains", "-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("Contains", "-p:Configuration=Debug", "-p:TieredCompilation=true")]
    [InlineData("Contains", "-p:Configuration=Release", "-p:TieredCompilation=false", "-p:UseSystemResourceKeys=true")]
    [InlineData("Others", "-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("Others", "-p:Configuration=Debug", "-p:TieredCompilation=true")]
    [InlineData("Others", "-p:Configuration=Release", "-p:TieredCompilation=false", "-p:UseSystemResourceKeys=true")]
    public void NoMidRunThrowOfAGenericChainAllocatesMoreThanTheSameSystemLinqCall(
        string group,
        params string[] properties)
    {
        var (source, links, sites, names) = Source(group == "Contains");

        var result = AllocationConsumer.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.Equal(links, result.GeneratedFiles.Sum(text => text.Split("[InterceptsLocation(").Length - 1));
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.Equal(sites, rows.Length);
        Assert.All(rows, row => Assert.Equal(row[4], row[3]));
        var silent = names.Where(
            name => rows.All(row => !row[0].StartsWith(name, StringComparison.Ordinal) || row[3] == "answered"));
        Assert.True(!silent.Any(), "no throw: " + string.Join(", ", silent));
        var over = rows.Where(row => Bytes(row[1]) > Bytes(row[2])).Select(row => string.Join(' ', row.Take(3)));
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);

    private static (string Source, int Links, int Sites, string[] Names) Source(bool contains)
    {
        var calls = new StringBuilder();
        var chains = new StringBuilder();
        var names = new List<string>();
        var links = 0;
        var index = 0;
        var shapes =
            from terminal in Terminals.Where(terminal => (terminal.Name == "Contains") == contains)
            from overList in new[] { false, true }
            from layout in Layouts
            where !overList || layout.Name is "select-where" or "select-select"
            from slot in Slots
            where Applies(slot, terminal, layout.Steps)
            select (terminal, overList, layout, slot);
        foreach (var (terminal, overList, layout, slot) in shapes)
        {
            var element = slot == "equals" ? "Bomb" : "int";
            var root = overList ? "list" : "array";
            var name = string.Join(' ', terminal.Name, terminal.Argument, root, layout.Name, slot);
            names.Add(terminal.Name + " " + terminal.Argument + " ");
            calls.Append("S" + index + ".Run(\"" + name + "\");\n");
            chains.Append(Site(index++, element, overList, layout.Steps, terminal, slot));
            links += layout.Steps.Length + 1;
        }

        var source = Program
            .Replace("@CALLS@", calls.ToString(), StringComparison.Ordinal)
            .Replace("@CHAINS@", chains.ToString(), StringComparison.Ordinal);
        return (source, links, index, [.. names.Distinct()]);
    }

    private static bool Applies(string slot, (string Name, string Argument) terminal, string[] steps) => slot switch
    {
        "q" => terminal.Argument == "q",
        "equals" => terminal.Name == "Contains",
        _ => steps.Contains(Step(slot)),
    };

    private static string Step(string slot) => slot switch
    {
        "f1" => "S1",
        "f2" => "S2",
        "f3" => "S3",
        "p1" => "W1",
        _ => "W2",
    };

    private static string Site(
        int index,
        string element,
        bool overList,
        string[] steps,
        (string Name, string Argument) terminal,
        string slot)
    {
        var root = overList ? "List<T>" : "T[]";
        var parameters = root + " a, Func<T, T> f1, Func<T, T> f2, Func<T, T> f3, "
            + "Func<T, bool> p1, Func<T, bool> p2, Func<T, bool> q, T value";
        var fluent = "a";
        var called = "a";
        foreach (var step in steps)
        {
            var (method, delegateName) = step[0] == 'S' ? ("Select", "f" + step[1]) : ("Where", "p" + step[1]);
            fluent += "." + method + "(" + delegateName + ")";
            called = "Enumerable." + method + "(" + called + ", " + delegateName + ")";
        }

        var argument = terminal.Argument.Length == 0 ? string.Empty : ", " + terminal.Argument;
        var fused = fluent + "." + terminal.Name + "(" + terminal.Argument + ")";
        var linq = "Enumerable." + terminal.Name + "(" + called + argument + ")";
        return "static class S" + index + "\n{\n"
            + "    static void Fused<T>(" + parameters + ")\n    {\n        _ = " + fused + ";\n    }\n\n"
            + "    static void Linq<T>(" + parameters + ")\n    {\n        _ = " + linq + ";\n    }\n\n"
            + "    public static void Run(string name)\n    {\n"
            + "        Go<" + element + ">(name, " + Values(element, overList, slot) + ");\n    }\n\n"
            + "    static void Go<T>(string name, " + parameters + ") =>\n"
            + "        Cost.Compare(name, () => Fused(a, f1, f2, f3, p1, p2, q, value),"
            + " () => Linq(a, f1, f2, f3, p1, p2, q, value));\n}\n";
    }

    private static string Values(string element, bool overList, string slot)
    {
        var bombs = string.Join(", ", Enumerable.Repeat("new()", 3));
        var items = element == "Bomb" ? "new Bomb[] { " + bombs + " }" : "new int[3]";
        var thrower = "x => throw new InvalidOperationException(\"lambda\")";
        string Pick(string name, string plain) => slot == name ? thrower : plain;
        return string.Join(
            ", ",
            overList ? "new(" + items + ")" : items,
            Pick("f1", "x => x"),
            Pick("f2", "x => x"),
            Pick("f3", "x => x"),
            Pick("p1", "x => true"),
            Pick("p2", "x => true"),
            Pick("q", "x => true"),
            element == "Bomb" ? "new Bomb()" : "-1");
    }
}
