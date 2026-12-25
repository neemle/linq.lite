using System.Text;
using LinqLite.Emit;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

// Append, Prepend and Concat over each other give what System.Linq gives: order, counts, moments and the count edge.
public sealed class WrapperMixTests
{
    private const string Head = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;


        """;

    private const string Tools = """


        static class T
        {
            public static string Show<TValue>(IEnumerable<TValue> values) =>
                "[" + string.Join(",", values.Select(value => value?.ToString() ?? "null")) + "]";

            public static TValue Named<TValue>(string name, TValue value)
            {
                Console.WriteLine(name);
                return value;
            }

            public static void Write<R>(Func<R> go)
            {
                try { Console.WriteLine(go()); }
                catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName); }
            }
        }

        class Own : List<int>, ICollection<int>, IEnumerable<int>
        {
            public static bool Fail = false;

            public static List<int> Made() => new Own { 1, 2 };

            int ICollection<int>.Count => Log("Count", base.Count + 1);

            void ICollection<int>.CopyTo(int[] array, int index)
            {
                Log("CopyTo", index);
                for (var at = 0; at < base.Count + 1; at++)
                {
                    array[index + at] = at * 100;
                }
            }

            IEnumerator<int> IEnumerable<int>.GetEnumerator()
            {
                Log("GetEnumerator", 0);
                return new List<int> { 50, 60 }.GetEnumerator();
            }

            private static int Log(string name, int value)
            {
                Console.WriteLine(name);
                return Fail ? throw new NotSupportedException(name) : value;
            }
        }
        """;

    // A null operand raises at its own link, after the items before it ran and before any later argument.
    private const string Moments = """
        var tail = new[] { 7 };
        int[] none = null!;
        List<int> noList = null!;
        foreach (var operand in new[] { none, new[] { 6 }, none, new[] { 8 } })
        {
            T.Write(() => tail.Append(T.Named("a", 1)).Concat(T.Named("b", operand)).Prepend(T.Named("c", 2)).Count());
            T.Write(() => tail.Concat(T.Named("a", tail)).Prepend(T.Named("b", 1)).Concat(T.Named("c", operand)).Sum());
            T.Write(() => T.Show(operand.Concat(tail).Append(T.Named("a", 1)).Concat(tail).ToList()));
        }

        foreach (var operand in new[] { noList, new List<int> { 6 }, noList })
        {
            T.Write(() => tail.Prepend(T.Named("a", 1)).Concat(T.Named("b", operand)).Append(T.Named("c", 2)).Count());
            T.Write(() => operand.Append(T.Named("a", 1)).Concat(operand).Prepend(T.Named("c", 2)).Sum());
            T.Write(() => T.Show(tail.Concat(tail).Append(T.Named("a", 1)).Concat(operand).ToList()));
        }

        var grown = new List<int> { 1 };
        T.Write(() => T.Show(grown.Append(Grow(2)).Concat(tail).Prepend(Grow(3)).Concat(grown).ToList()));
        T.Write(() => tail.Concat(grown).Append(Grow(4)).Prepend(Grow(5)).Count());

        int Grow(int value)
        {
            grown.Add(value);
            return value * 10;
        }

        var swing = new[] { int.MaxValue };
        T.Write(() => swing.Append(1).Concat(new[] { -5 }).Sum());
        T.Write(() => swing.Concat(new[] { -5 }).Append(1).Prepend(2).Sum());
        T.Write(() => swing.Prepend(-5).Concat(new[] { 1 }).Append(4).Sum());

        var held = new object();
        var other = new object();
        var objects = new List<object?> { null, held };
        var all = objects.Append(other).Concat(objects).Prepend(held).ToList();
        object?[] expected = { held, null, held, other, null, held };
        Console.WriteLine(all.Count + " " + all.Zip(expected).All(pair => ReferenceEquals(pair.First, pair.Second)));
        """;

    private const string Subclass = """
        var tail = new[] { 7 };
        var tailList = new List<int> { 7 };
        foreach (var fail in new[] { false, true })
        {
            Own.Fail = fail;
            T.Write(() => tail.Append(1).Concat(Own.Made()).Prepend(2).Count());
            T.Write(() => tail.Concat(tailList).Prepend(1).Append(2).Concat(Own.Made()).Sum());
            T.Write(() => T.Show(tail.Prepend(1).Concat(tail).Append(2).Concat(Own.Made()).Append(3).ToList()));
            T.Write(() => tailList.Append(1).Concat(Own.Made()).Append(2).Append(3).Sum());
            T.Write(() => T.Show(tail.Concat(Own.Made()).Append(1).Concat(tailList).ToList()));
            T.Write(() => Own.Made().Append(1).Concat(tail).Prepend(2).Count());
            T.Write(() => Own.Made().Concat(Own.Made()).Append(1).Sum());
        }

        Own.Fail = false;
        T.Write(() => tail.Append(1).Concat(tailList).Prepend(2).Count());
        """;

    // An item over a concatenation is counted as the running library counts it, past the range of an int.
    private const string Overflow = """
        var most = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
        if (most < 4L << 30)
        {
            Console.WriteLine("skipped: under 4 GB of memory");
            return;
        }

        var big = new byte[Array.MaxLength];
        var small = new byte[56];
        T.Write(() => big.Concat(small).Count());
        T.Write(() => big.Concat(small).Append((byte)1).Count());
        T.Write(() => big.Concat(small).Prepend((byte)1).Prepend((byte)1).Count());
        T.Write(() => big.Concat(small).Append((byte)1).ToList().Count);
        T.Write(() => big.Concat(small).Concat(new byte[1]).Prepend((byte)1).Count());
        T.Write(() => big.Append((byte)1).Concat(small).Count());
        T.Write(() => big.Concat(small).Append((byte)1).Concat(small).Count());
        T.Write(() => big.Concat(new byte[1]).Append((byte)1).Count());
        """;

    [Theory]
    [InlineData("int", "3, -2", "5", "11|12|13|14|15|16|17|18")]
    [InlineData("string?", "\"a\", null", "\"b\"", "\"p\"|null|\"q\"|\"r\"|\"s\"|\"t\"|null|\"u\"")]
    public void EveryMixToFourLinksAndLongerOnesGiveTheOrderOfSystemLinq(
        string element,
        string values,
        string more,
        string items) => AssertAllAccepted(Head + Mixed(element, values, more, items.Split('|')) + Tools);

    [Theory]
    [InlineData(Moments)]
    [InlineData(Subclass)]
    [InlineData(Overflow)]
    public void AMixRaisesAndCountsWhereSystemLinqDoes(string program) => AssertAllAccepted(Head + program + Tools);

    // Only an item after a concatenation can pass the range where the libraries differ, so only it is tested for.
    [Theory]
    [InlineData("AC", TerminalKind.Count, 0)]
    [InlineData("CA", TerminalKind.Count, 1)]
    [InlineData("CAC", TerminalKind.ToList, 1)]
    [InlineData("CPCA", TerminalKind.Sum, 0)]
    public void OnlyACountOfAnItemOverAConcatenationLeavesAtTheTerminal(string links, TerminalKind kind, int tests)
    {
        // The terminal's body is a method of its own, or stands in its interceptor: both are read.
        var name = kind.ToString() + links.Length;
        var bodies = Methods(links, kind)
            .Where(method => method.Identifier.Text == name
                || method.Identifier.Text.StartsWith(name + "_", StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(bodies);
        Assert.Equal(tests, string.Concat(bodies.Select(method => method.Body!.ToString()))
            .Split("2147483647").Length - 1);
    }

    // The links are called again in their order; an item that a Count does not hold is rebuilt as its default.
    [Fact]
    public void ALinkWithAForeignOperandRebuildsTheLinksBeforeIt()
    {
        var link = Method("ACL", TerminalKind.Count, "Concat2");

        Assert.Contains("default", link, StringComparison.Ordinal);
        Assert.True(link.IndexOf("Enumerable.Append", StringComparison.Ordinal) >= 0);
        Assert.True(link.IndexOf("_source = null", StringComparison.Ordinal)
            < link.LastIndexOf("Enumerable.Concat", StringComparison.Ordinal));
    }

    private static string Method(string links, TerminalKind kind, string name) =>
        Methods(links, kind).Single(method => method.Identifier.Text == name).Body!.ToString();

    private static IEnumerable<MethodDeclarationSyntax> Methods(string links, TerminalKind kind) =>
        CSharpSyntaxTree.ParseText(Emitter.Emit(EmitterPlans.Build(links, kind)).Render()).GetRoot()
            .DescendantNodes().OfType<MethodDeclarationSyntax>();

    private static void AssertAllAccepted(string source)
    {
        Parity.Intercepted(source);

        string[] wrappers = ["Append.", "Prepend.", "Concat."];
        var chains = ReportReader.Chains(Harness.Report(source).Report)
            .Where(chain => wrappers.Any(link => chain.Chain.StartsWith(link, StringComparison.Ordinal)))
            .ToList();
        Assert.NotEmpty(chains);
        Assert.All(chains, chain => Assert.Equal(string.Empty, chain.Reason));
    }

    private static string Mixed(string element, string values, string more, string[] items)
    {
        var text = new StringBuilder(element + "[] array = { " + values + " };\n" + element + "[] none = { };\n");
        text.Append("var list = new List<" + element + ">(array);\nvar noList = new List<" + element + ">();\n");
        text.Append(element + "[] b = { " + more + " };\nvar l = new List<" + element + "> { " + more + " };\n");
        text.Append(element + "[] e = { };\n");
        foreach (var links in Orders())
        {
            foreach (var root in new[] { "array", "none", "list", "noList" })
            {
                var chain = root + Links(links, items, root is "array" or "noList" ? 0 : 1);
                text.Append("T.Write(() => T.Show(" + chain + ".ToList()));\n");
                text.Append("T.Write(() => " + chain + ".Count());\n");
                text.Append(element == "int" ? "T.Write(() => " + chain + ".Sum());\n" : string.Empty);
            }
        }

        return text.ToString();
    }

    private static string Links(string links, string[] items, int turn)
    {
        string[] operands = ["b", "l", "e"];
        return string.Concat(links.Select((link, index) => link switch
        {
            'A' => ".Append(" + items[index] + ")",
            'P' => ".Prepend(" + items[index] + ")",
            _ => ".Concat(" + operands[(index + turn) % operands.Length] + ")",
        }));
    }

    private static IEnumerable<string> Orders()
    {
        IEnumerable<string> grown = [string.Empty];
        var all = new List<string>();
        for (var length = 1; length <= 4; length++)
        {
            grown = [.. grown.SelectMany(links => "APC".Select(link => links + link))];
            all.AddRange(grown);
        }

        return all.Where(links => links.Contains('C', StringComparison.Ordinal) && links.Trim('C').Length > 0)
            .Concat(["CAACCP", "PCAPCCA", "ACPCACPC"]);
    }
}
