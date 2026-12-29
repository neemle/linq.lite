using LinqLite.Integration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace LinqLite.Integration.Tests;

// The further sequences of Zip and SelectMany: an array and a list are walked in place, whatever their static type,
// and every other sequence, a subclass of List<T> with its own enumerator included, as System.Linq walks it.
public sealed class ElementCursorTests
{
    private const string Kinds = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;

        int[] a = { 1, 2, 3, 4 };
        List<int> l = new() { 1, 2, 3, 4 };
        int[] shorter = { 7, 8 };
        List<int> longer = new() { 9, 8, 7, 6, 5 };
        IEnumerable<int> hidden = new[] { 3, 1 };
        IEnumerable<int> hiddenList = new List<int> { 4, 2 };
        List<int> own = new Reversed { 1, 2, 3 };
        HashSet<int> set = new() { 5, 6, 7 };
        object[] objects = { "x", "y" };
        string[] words = { "u", "v", "w" };
        Item[] items =
        {
            new(new[] { 1, 2 }, new() { 3 }),
            new(new int[0], new()),
            new(new[] { 3 }, new() { 4, 5 }),
        };

        Log(() => a.Zip(shorter).Count());
        Log(() => a.Zip(longer).Select(p => p.First * 10 + p.Second).Sum());
        Log(() => l.Zip(hidden).Select(p => p.First * 10 + p.Second).Sum());
        Log(() => a.Zip(hiddenList, (x, y) => x * 10 + y).Sum());
        Log(() => a.Zip(own, (x, y) => x * 10 + y).Sum());
        Log(() => a.Zip(set, (x, y) => x * 10 + y).Sum());
        Log(() => a.Zip(Lazy(3), (x, y) => x * 10 + y).Sum());
        Log(() => a.Zip(shorter, longer).Select(t => t.First * 100 + t.Second * 10 + t.Third).Sum());
        Log(() => a.Zip(Lazy(2), own).Count());
        Log(() => objects.Zip(words).Select(p => (string)p.First + p.Second).Last());
        Log(() => a.Zip(longer, (x, y) => { longer.Add(x); return y; }).Sum());
        Log(() => items.SelectMany(i => i.Array).Sum());
        Log(() => items.SelectMany(i => i.List).Sum());
        Log(() => items.SelectMany(i => (IEnumerable<int>)i.Array).Count());
        Log(() => items.SelectMany(i => own).Sum());
        Log(() => items.SelectMany(i => Lazy(i.Array.Length)).Sum());
        Log(() => items.SelectMany((i, at) => at == 1 ? null! : i.Array).Count());
        Log(() => items.SelectMany(i => i.List, (i, x) => i.Array.Length * 10 + x).Sum());
        Log(() => items.SelectMany(i => i.List).Where(x => { if (x == 4) { items[2].List.Add(x); } return true; })
            .Sum());
        Log(() => words.SelectMany(w => w + "!").Count());
        Log(() => items.SelectMany(i => i.Array.Where(x => x > 1)).Sum());
        Log(() => items.SelectMany(i => new[] { i.Array.Length, i.List.Count }).Sum());
        Log(() => items.SelectMany(Listed).Sum());
        Log(() => items.Skip(1).Take(2).SelectMany(i => i.List).Where(x => x > 3).Select(x => x * 2).ToList().Count);

        static List<int> Listed(Item item) => item.List;

        static void Log<T>(Func<T> call)
        {
            try { Console.WriteLine(call()); }
            catch (Exception e) { Console.WriteLine(e.GetType().Name); }
        }

        static IEnumerable<int> Lazy(int count)
        {
            Console.Write("(");
            try
            {
                for (var n = 1; n <= count; n++) yield return n;
            }
            finally { Console.Write(")"); }
        }

        sealed record Item(int[] Array, List<int> List);

        sealed class Reversed : List<int>, IEnumerable<int>
        {
            IEnumerator<int> IEnumerable<int>.GetEnumerator()
            {
                for (var n = Count - 1; n >= 0; n--) yield return this[n];
            }
        }
        """;

    private const string Warm = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var data = new Data();
        foreach (var call in Chains.All)
        {
            for (var n = 0; n < 100; n++) call(data);
            var least = long.MaxValue;
            for (var n = 0; n < 10; n++)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                call(data);
                least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
            }

            Console.WriteLine(least);
        }

        sealed record Item(int[] Array, List<int> List);

        sealed class Data
        {
            public int[] A = { 1, 2, 3, 4 };
            public List<int> L = new() { 1, 2, 3, 4 };
            public List<int> None = new();
            public static readonly List<int> Nothing = new();
            public Item[] Items = { new(new[] { 1, 2 }, new() { 3 }), new(new[] { 3 }, new() { 4, 5 }) };
        }

        static class Chains
        {
            public static readonly Func<Data, int>[] All =
            {
                d => d.A.Zip(d.L).Count(),
                d => d.L.Zip(d.A).Any() ? 1 : 0,
                d => d.A.Zip(d.A).First().First,
                d => d.L.Zip(d.L).Last().Second,
                d => d.A.Zip(d.L).Select(p => p.Second).Sum(),
                d => d.L.Zip(d.A, (x, y) => x + y).Sum(),
                d => d.A.Zip(d.L, d.A).Count(),
                d => d.A.Zip(d.None).Count(),
                d => d.None.Zip(d.A, d.None).Count(),
                d => d.Items.SelectMany(i => Data.Nothing).Count(),
                d => d.Items.SelectMany(i => i.Array).Count(),
                d => d.Items.SelectMany(i => i.List).Sum(),
                d => d.Items.SelectMany(i => i.Array).Any() ? 1 : 0,
                d => d.Items.SelectMany(i => i.List).First(),
                d => d.Items.SelectMany(i => i.Array).Where(x => x > 1).Count(),
                d => d.Items.SelectMany(i => i.List, (i, x) => x).Sum(),
            };
        }
        """;

    [Fact]
    public void EveryKindOfFurtherSequenceAnswersAsSystemLinqWalksIt()
    {
        var run = Harness.Report(Kinds);

        var chains = ReportReader.Chains(run.Report)
            .Where(chain => chain.Chain.Contains("Zip", StringComparison.Ordinal)
                || chain.Chain.Contains("SelectMany", StringComparison.Ordinal))
            .ToList();

        Assert.Empty(run.Result.Diagnostics);
        Assert.Equal(24, chains.Count);
        Assert.All(chains, chain => Assert.Equal("Intercepted", chain.Outcome));
        Parity.AssertIntercepted(Harness.Classic(Kinds), run.Result);
    }

    // System.Linq opens an empty list as an enumerator that ends and never looks at the list again.
    [Theory]
    [InlineData("a.Select(x => { s.Add(x); return x; }).Zip(s).Count()")]
    [InlineData("a.Where(x => { s.Add(x); return true; }).Zip(s).ToList()")]
    [InlineData("a.Select(x => { s.Add(x); return x; }).Zip(s, (x, y) => x + y).Count()")]
    [InlineData("a.Select(x => { s.Add(x); return x; }).Zip(s, two).Count()")]
    [InlineData("a.Select(x => { s.Add(x); return x; }).Zip(two, s).ToArray()")]
    [InlineData("a.Zip(s, new Adds(s)).Count()")]
    [InlineData("s.Zip(new Adds(s)).Count()")]
    [InlineData("s.Zip(new Adds(s), (x, y) => x + y).ToList()")]
    [InlineData("s.Zip(two, new Adds(s)).Count()")]
    [InlineData("s.Zip(new Adds(s)).Take(1).Count()")]
    [InlineData("s.Zip(new Adds(s)).Skip(1).ToList()")]
    public void AnEmptyListFilledAfterItIsOpenedEndsTheWalkAsInSystemLinq(string chain)
    {
        const string locals = """
            int[] two = { 10, 20 };
            List<int> s = new();

            """;
        const string adding = """

            sealed class Adds(List<int> grown) : IEnumerable<int>
            {
                public IEnumerator<int> GetEnumerator()
                {
                    grown.Add(1);
                    return ((IEnumerable<int>)new[] { 1, 2 }).GetEnumerator();
                }

                System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
            }

            """;

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap([chain], locals) + adding, "Zip");
    }

    [Theory]
    [InlineData(LanguageVersion.CSharp12)]
    [InlineData(LanguageVersion.Latest)]
    public void TheWalksCompileInAStrictConsumerWithNullableElements(LanguageVersion version)
    {
        const string source = """
            using System.Collections.Generic;
            using System.Linq;

            static class Program
            {
                static void Main()
                {
                    var names = new List<string?> { "a", null };
                    var rows = new[] { new[] { "b" } };
                    _ = names.Zip(rows, (name, row) => name + row.Length).Count();
                    _ = rows.SelectMany(row => (IEnumerable<string?>)row).Count();
                    _ = rows.Zip(names, (row, name) => name).ToList();
                }
            }
            """;

        var cell = Harness.Cell(source, version, OptimizationLevel.Release);

        Assert.Empty(cell.Broken);
        Assert.NotEmpty(cell.Sources);
    }

    [Fact]
    public void AWarmWalkOverArraysAndListsAllocatesNothing()
    {
        var run = Harness.Report(Warm);
        var chains = ReportReader.Chains(run.Report);

        Assert.All(chains, chain => Assert.Equal("Intercepted", chain.Outcome));
        Assert.Equal(Enumerable.Repeat("0", chains.Length), run.Result.Output.Split('\n',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }
}
