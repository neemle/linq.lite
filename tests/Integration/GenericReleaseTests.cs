using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericReleaseTests
{
    private const string Probe = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Reflection;

        int[] a = { 1, 2, 3 };
        Func<int, bool> p = x => x > 1;
        Func<int, int> f = x => x * 2;
        try { Console.WriteLine(G.Run(a, p, f, CHAIN)); }
        catch (ArgumentNullException e) { Console.WriteLine("ANE " + e.ParamName); }
        W.Dump(typeof(G).Assembly);

        static class G
        {
            public static int Run<T>(T[] a, Func<T, bool> p, Func<T, int> f, Func<int, int> g)
                => a.Where(p).Select(f).Select(g).Sum();
        }
        """ + Walker;

    private const string SlotProbe = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Reflection;

        int[] a = { 1, 2, 3 };
        Func<int, bool> p = x => x > 1;
        Func<int, bool> q = QUERY;
        Func<int, int> f = FIRST;
        Func<int, int> g = SECOND;
        try { Console.WriteLine(G.Run(a, p, q, f, g)); }
        catch (ArgumentNullException e) { Console.WriteLine("ANE " + e.ParamName); }
        catch (InvalidOperationException) { Console.WriteLine("IOE"); }
        W.Dump(typeof(G).Assembly);

        static class G
        {
            public static int Run<T>(T[] a, Func<T, bool> p, Func<T, bool> q, Func<T, int> f, Func<int, int> g)
                => CHAIN;
        }
        """ + Walker;

    private const string Walker = """


        static class W
        {
            private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;

            private static readonly string[] Links = { "_spare", "_prev", "Sibling" };

            public static void Dump(Assembly assembly)
            {
                var found = assembly.GetTypes()
                    .Where(t => t.IsGenericTypeDefinition)
                    .Select(Close)
                    .SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.NonPublic))
                    .Where(f => f.IsDefined(typeof(ThreadStaticAttribute), false))
                    .Select(f => (Name: Short(f.FieldType), Free: f))
                    .OrderBy(t => t.Name);
                foreach (var (name, free) in found)
                {
                    var node = free.GetValue(null);
                    Console.WriteLine(name + " " + (node is not null));
                    for (var first = true; node is not null; first = false)
                    {
                        if (!first) Console.WriteLine(Short(node.GetType()) + " True");
                        Print(node);
                        node = node.GetType().GetField("_spare", Fields)?.GetValue(node);
                    }
                }
            }

            private static void Print(object node)
            {
                var references = node.GetType().GetFields(Fields)
                    .Where(x => !x.FieldType.IsValueType && !Links.Contains(x.Name))
                    .OrderBy(x => x.Name);
                foreach (var held in references)
                    Console.WriteLine("  " + held.Name + " " + (held.GetValue(node) is null));
            }

            private static Type Close(Type open) =>
                open.MakeGenericType(Enumerable.Repeat(typeof(int), open.GetGenericArguments().Length).ToArray());

            private static string Short(Type type) => type.Name[(type.Name.IndexOf("__") + 2)..];
        }
        """;

    private static readonly GenericReleaseCase[] All =
    [
        new(
            "where-select-null-selector",
            "a.Where(p).Select(f).Sum()",
            "x => true",
            "null!",
            "x => x",
            "ANE selector",
            "Carrier`2 False",
            "Prefix`1 True",
            "  _source True",
            "  _where0 True"),
        new(
            "where-where-null-predicate",
            "a.Where(p).Where(q).Count()",
            "null!",
            "x => x",
            "x => x",
            "ANE predicate",
            "Carrier`1 True",
            "  _source True",
            "  _where0 True",
            "  _where1 True"),
        Throwing("select-select-sum-first-throws", "Sum", Throws, "x => x"),
        Throwing("select-select-sum-second-throws", "Sum", "x => x", Throws),
        Throwing("select-select-count-first-throws", "Count", Throws, "x => x"),
        Throwing("select-select-count-second-throws", "Count", "x => x", Throws),
        new(
            "select-select-select-null-third-selector",
            "a.Select(f).Select(g).Select((Func<int, int>)null!).Sum()",
            "x => true",
            "x => x",
            "x => x",
            ["ANE selector", .. Carriers(2)]),
        ThrowingChain("select-select-tolist-first-throws", ToListChain, Throws, "x => x", 2),
        ThrowingChain("select-select-tolist-second-throws", ToListChain, "x => x", Throws, 2),
        ThrowingChain(
            "select-select-select-sum-second-throws",
            Three("x => x", "Sum()"),
            "x => x",
            Throws,
            3),
        ThrowingChain(
            "select-select-select-sum-third-throws",
            Three(ThrowsAtThree, "Sum()"),
            "x => x",
            "x => x",
            3),
        ThrowingChain(
            "select-select-select-tolist-second-throws",
            Three("x => x", ToListTerminal),
            "x => x",
            Throws,
            3),
        ThrowingChain(
            "select-select-select-tolist-third-throws",
            Three(ThrowsAtThree, ToListTerminal),
            "x => x",
            "x => x",
            3),
        BufferedToList("where-select-select-tolist-first-throws", Throws, "x => x"),
        BufferedToList("where-select-select-tolist-second-throws", "x => x", Throws),
        new(
            "where-where-where-null-third-predicate",
            "a.Where(p).Where(q).Where((Func<T, bool>)null!).Count()",
            "x => true",
            "x => x",
            "x => x",
            "ANE predicate",
            "Carrier`1 True",
            "  _source True",
            "  _where0 True",
            "  _where1 True",
            "  _where2 True"),
        new(
            "where-where-select-null-selector",
            "a.Where(p).Where(q).Select((Func<T, int>)null!).Sum()",
            "x => true",
            "x => x",
            "x => x",
            "ANE selector",
            "Carrier`2 False",
            "Prefix`1 True",
            "  _source True",
            "  _where0 True",
            "  _where1 True"),
        new(
            "select-select-select-select-null-fourth-selector",
            "a.Select(f).Select(g).Select(x => x).Select((Func<int, int>)null!).Sum()",
            "x => true",
            "x => x",
            "x => x",
            ["ANE selector", .. Carriers(3)]),
        TwoSites(
            "two-where-sites-null-predicate-at-the-second",
            "a.Where(p).Where(q).Count() + a.Where(p).Where((Func<T, bool>)null!).Count()",
            "ANE predicate"),
        TwoSites(
            "two-where-sites-throwing-predicate-at-the-second",
            "a.Where(p).Where(q).Count() + a.Where(p).Where(x => throw new InvalidOperationException()).Count()",
            "IOE"),
    ];

    public static TheoryData<string> Names
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var item in All)
            {
                data.Add(item.Name);
            }

            return data;
        }
    }

    private static string ToListChain => "a.Select(f).Select(g).ToList() is { } list ? list.Count : -1";

    private static string Throws => "x => x == 2 ? throw new InvalidOperationException() : x";

    private static string ThrowsAtThree => "x => x == 3 ? throw new InvalidOperationException() : x";

    private static string ToListTerminal => "ToList() is { } list ? list.Count : -1";

    [Fact]
    public void ANullSelectorAtALaterLinkReturnsEveryCarrierBeforeItToItsFreeSlotWithNoReferenceKept()
    {
        var source = Probe.Replace("CHAIN", "(Func<int, int>)null!", StringComparison.Ordinal);

        var generated = Harness.Run(source);

        Assert.Null(generated.Failure);
        Assert.Equal(
            Lines(
                "ANE selector",
                "Carrier`2 True",
                "  _select1 True",
                "  _source True",
                "  _where0 True",
                "Prefix`1 True",
                "  _source True",
                "  _where0 True"),
            generated.Output);
    }

    [Fact]
    public void ACompletedChainReturnsItsCarriersToTheirFreeSlots()
    {
        var source = Probe.Replace("CHAIN", "x => x + 1", StringComparison.Ordinal);

        var generated = Harness.Run(source);

        Assert.Null(generated.Failure);
        Assert.Contains("Carrier`2 True" + Environment.NewLine, generated.Output, StringComparison.Ordinal);
        Assert.Contains("Carrier`3 True" + Environment.NewLine, generated.Output, StringComparison.Ordinal);
        Assert.Contains("Prefix`1 True" + Environment.NewLine, generated.Output, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void ALinkThatFailsLeavesEveryCarrierInItsFreeSlotWithNoReferenceKept(string name)
    {
        var item = All.Single(candidate => candidate.Name == name);

        var generated = Harness.Run(item.Program(SlotProbe));

        Assert.Null(generated.Failure);
        Assert.Equal(item.Output(), generated.Output);
    }

    private static string Lines(params string[] lines) =>
        string.Concat(lines.Select(line => line + Environment.NewLine));

    private static string Three(string third, string terminal) =>
        "a.Select(f).Select(g).Select(" + third + ")." + terminal;

    private static IEnumerable<string> Carriers(int selects) =>
        new[] { "Carrier`2 True", "  _select0 True", "  _source True" }
            .Concat(Enumerable.Range(1, selects - 1)
                .SelectMany(level => new[] { "Carrier`" + (level + 2) + " True", "  _select" + level + " True" }));

    private static GenericReleaseCase TwoSites(string name, string chain, string thrown)
    {
        string[] free = ["Carrier`1 True", "  _source True", "  _where0 True", "  _where1 True"];
        return new(name, chain, "x => true", "x => x", "x => x", [thrown, .. free, .. free]);
    }

    private static GenericReleaseCase BufferedToList(string name, string first, string second) =>
        new(
            name,
            "a.Where(p).Select(f).Select(g)." + ToListTerminal,
            "x => true",
            first,
            second,
            "IOE",
            "Carrier`2 True",
            "  _select1 True",
            "  _source True",
            "  _where0 True",
            "Carrier`3 True",
            "  _select2 True",
            "Prefix`1 True",
            "  _source True",
            "  _where0 True");

    private static GenericReleaseCase Throwing(string name, string terminal, string first, string second) =>
        ThrowingChain(name, "a.Select(f).Select(g)." + terminal + "()", first, second, 2);

    private static GenericReleaseCase ThrowingChain(
        string name,
        string chain,
        string first,
        string second,
        int selects) =>
        new(name, chain, "x => true", first, second, ["IOE", .. Carriers(selects)]);
}
