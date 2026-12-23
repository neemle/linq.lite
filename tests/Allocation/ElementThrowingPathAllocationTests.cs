using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ElementThrowingPathAllocationTests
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

            public static void Pair(string name, Action<bool> generated, Action<bool> linq)
            {
                var (bytes, text) = Of(() => Both(generated));
                var (expected, message) = Of(() => Both(linq));
                Console.WriteLine(name + "|" + bytes + "|" + expected + "|" + text + "|" + message);
            }

            private static void Both(Action<bool> go)
            {
                try { go(true); }
                catch (InvalidOperationException raised) { Thrown = raised.GetType().Name + " " + raised.Message; }
                go(false);
            }

            private static string? Thrown;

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
                    if (Thrown is not null) text = Thrown;
                    Thrown = null;
                }

                return (least, text);
            }
        }

        [InlineArray(1024)]
        struct Big
        {
            private long first;
        }

        sealed class Bomb : IEquatable<Bomb>
        {
            public bool Equals(Bomb? other) => throw new InvalidOperationException("equals");
        }

        static class Boom
        {
            public static int Index() => throw new InvalidOperationException("index");

            public static T Value<T>(T value) => throw new InvalidOperationException("value");
        }

        @CHAINS@
        """;

    private static readonly (string Name, string Fluent, string Static)[] Layouts =
    [
        ("where", "a.Where(p)", "Enumerable.Where(a, p)"),
        ("select", "a.Select(f)", "Enumerable.Select(a, f)"),
        ("select-where", "a.Select(f).Where(p)", "Enumerable.Where(Enumerable.Select(a, f), p)"),
        ("where-select", "a.Where(p).Select(f)", "Enumerable.Select(Enumerable.Where(a, p), f)"),
        ("select-select", "a.Select(f).Select(f)", "Enumerable.Select(Enumerable.Select(a, f), f)"),
    ];

    private static readonly Path[] Raising =
    [
        new("ElementAt", "-1", 3),
        new("ElementAt", "9", 3),
        new("ElementAt", "0", 0),
        new("ElementAt", "2", 3, Throwing: "p"),
        new("ElementAt", "2", 3, Throwing: "f"),
        new("Contains", "value", 3, Throwing: "p"),
        new("Contains", "value", 3, Throwing: "f"),
        new("Contains", "value", 3, Throwing: "equals"),
    ];

    private static readonly Path[] NullArguments =
    [
        .. new[] { "a", "p", "f" }.SelectMany(missing => new Path[]
        {
            new("ElementAt", "1", 3, Missing: missing),
            new("ElementAtOrDefault", "1", 3, Missing: missing),
            new("Contains", "value", 3, Missing: missing),
        }),
    ];

    private static readonly Path[] Arguments =
    [
        new("ElementAt", "Boom.Index()", 3, Next: "1"),
        new("ElementAtOrDefault", "Boom.Index()", 3, Next: "1"),
        new("Contains", "Boom.Value(value)", 3, Next: "value"),
    ];

    private static readonly string[] Elements = ["int", "Big", "Bomb"];

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=true")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:UseSystemResourceKeys=true")]
    public void NoThrowingPathOfTheNewTerminalsAllocatesMoreThanTheSameSystemLinqCall(params string[] properties)
    {
        var (source, links, sites) = Source();

        var result = AllocationConsumer.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.Equal(links, result.GeneratedFiles.Sum(text => text.Split("[InterceptsLocation(").Length - 1));
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.Equal(sites, rows.Length);
        var keys = properties.Contains("-p:UseSystemResourceKeys=true");
        Assert.All(rows, row => Assert.Equal(Compared(row[0], row[4], keys), Compared(row[0], row[3], keys)));
        Assert.All(rows, row => Assert.NotEqual("answered", row[3]));
        var over = rows.Where(row => Bytes(row[1]) > Bytes(row[2])).Select(row => string.Join(' ', row.Take(3)));
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);

    private static string Compared(string name, string text, bool resourceKeys) =>
        resourceKeys
        && name.Contains(" array ", StringComparison.Ordinal)
        && name.Contains(" ElementAt 0 0 ", StringComparison.Ordinal)
            ? text.Split(' ')[0]
            : text;

    private static IEnumerable<Path> Paths(string element, (string Name, string Fluent, string Static) layout)
    {
        var thrown = Raising.Where(path => path.Throwing is null || Applies(path.Throwing, element, layout));
        var nulls = NullArguments.Where(
            path => path.Missing is "a" || layout.Fluent.Contains("(" + path.Missing + ")"));
        var later = element == "Bomb" ? [] : Arguments;
        return thrown.Where(path => element != "Bomb" || path.Throwing is "equals" or null).Concat(nulls).Concat(later);
    }

    private static bool Applies(string throwing, string element, (string Name, string Fluent, string Static) layout) =>
        throwing switch
        {
            "equals" => element == "Bomb",
            _ => element != "Bomb" && layout.Fluent.Contains("(" + throwing + ")"),
        };

    private static (string Source, int Links, int Sites) Source()
    {
        var calls = new StringBuilder();
        var chains = new StringBuilder();
        var links = 0;
        var index = 0;
        var shapes =
            from element in Elements
            from generic in new[] { false, true }
            from overList in new[] { false, true }
            from layout in Layouts
            from path in Paths(element, layout)
            select (element, generic, overList, layout, path);
        foreach (var (element, generic, overList, layout, path) in shapes)
        {
            var name = string.Join(' ', element, generic ? "generic" : "closed", overList ? "list" : "array",
                layout.Name, path.Method, path.Argument, path.Elements, path.Missing, path.Throwing, path.Next);
            calls.Append("S" + index + ".Run(\"" + name + "\");\n");
            chains.Append(Site(index++, element, generic, overList, layout, path));
            links += layout.Fluent.Split('.').Length;
        }

        var source = Program
            .Replace("@CALLS@", calls.ToString(), StringComparison.Ordinal)
            .Replace("@CHAINS@", chains.ToString(), StringComparison.Ordinal);
        return (source, links, index);
    }

    private static string Site(
        int index,
        string element,
        bool generic,
        bool overList,
        (string Name, string Fluent, string Static) layout,
        Path path)
    {
        var type = generic ? "T" : element;
        var root = overList ? "List<" + type + ">" : type + "[]";
        var parameters = root + " a, Func<" + type + ", bool> p, Func<" + type + ", " + type + "> f, " + type
            + " value";
        var fluent = layout.Fluent + "." + path.Method + "(" + path.Argument + ")";
        var called = "Enumerable." + path.Method + "(" + layout.Static + ", " + path.Argument + ")";
        var open = generic ? "<T>" : string.Empty;
        var flagged = path.Next is null ? parameters : parameters + ", bool fail";
        var declared = "(" + flagged + ")\n    {\n        ";
        var instantiated = generic ? "<" + element + ">" : string.Empty;
        return "static class S" + index + "\n{\n"
            + "    static void Fused" + open + declared + Body(fluent, path) + "\n    }\n\n"
            + "    static void Linq" + open + declared + Body(called, path) + "\n    }\n\n"
            + "    public static void Run(string name)\n    {\n"
            + "        Go" + instantiated + "(name, " + CallArguments(element, overList, path)
            + ");\n    }\n\n"
            + "    static void Go" + open + "(string name, " + parameters + ") =>\n"
            + "        " + Compare(path) + ";\n}\n";
    }

    private static string Compare(Path path) => path.Next is null
        ? "Cost.Compare(name, () => Fused(a, p, f, value), () => Linq(a, p, f, value))"
        : "Cost.Pair(name, fail => Fused(a, p, f, value, fail), fail => Linq(a, p, f, value, fail))";

    private static string Body(string call, Path path) => path.Next is null
        ? "_ = " + call + ";"
        : "_ = " + call.Replace(path.Argument, "(fail ? " + path.Argument + " : " + path.Next + ")",
            StringComparison.Ordinal) + ";";

    private static string CallArguments(string element, bool overList, Path path)
    {
        var bombs = string.Join(", ", Enumerable.Repeat("new()", path.Elements));
        var values = element == "Bomb" ? "new Bomb[] { " + bombs + " }" : "new " + element + "[" + path.Elements + "]";
        var thrower = "x => throw new InvalidOperationException(\"lambda\")";
        return string.Join(
            ", ",
            path.Missing == "a" ? "null!" : overList ? "new(" + values + ")" : values,
            path.Missing == "p" ? "null!" : path.Throwing == "p" ? thrower : "x => true",
            path.Missing == "f" ? "null!" : path.Throwing == "f" ? thrower : "x => x",
            element == "Bomb" ? "new Bomb()" : "default");
    }

    private sealed record Path(
        string Method,
        string Argument,
        int Elements,
        string? Missing = null,
        string? Throwing = null,
        string? Next = null);
}
