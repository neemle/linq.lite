using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

// The later operators in the shapes programs write, against System.Linq's bytes on the first call of each chain and
// on later calls over a hundred elements, over none and over one. Both sides are one program in fresh Release
// processes, the classic one with the generator off, and the answers of the two are compared as well. Both builds a
// consumer makes are measured: an unoptimised one keeps every box the generated code writes.
public sealed class LaterOperatorAllocationTests
{
    private static readonly (string Name, string Chain)[] Cells =
    [
        ("reverse-array", "d.Ints.Select(x => x + 2).Reverse().ToList()"),
        ("reverse-first", "d.Ints.Where(x => x > 20).Reverse().FirstOrDefault()"),
        ("reverse-where", "d.Ints.Where(x => x > 20).Reverse().ToList()"),
        ("reverse-select", "d.List.Select(x => x + 1).Reverse().ToArray()"),
        ("reverse-root-array", "d.Ints.Reverse().ToArray()"),
        ("reverse-root-list", "d.Ints.Reverse().ToList()"),
        ("reverse-root-first", "d.Ints.Reverse().FirstOrDefault()"),
        ("reverse-root-match", "d.Ints.Reverse().FirstOrDefault(x => x < 40)"),
        ("reverse-select-sum", "d.Ints.Select(x => x + 2).Reverse().Sum()"),
        ("many-plain-count", "d.Orders.SelectMany(o => o.Items).Count()"),
        ("many-plain-list", "d.Orders.SelectMany(o => o.Items).ToList()"),
        ("many-plain-array", "d.Orders.SelectMany(o => o.Items).ToArray()"),
        ("many-indexed-count", "d.Orders.SelectMany((o, i) => o.Items).Count()"),
        ("chunk-count", "d.Ints.Chunk(10).Count()"),
        ("chunk-array", "d.Ints.Chunk(10).ToArray()"),
        ("chunk-list", "d.List.Chunk(16).ToList()"),
        ("chunk-first", "d.List.Chunk(16).FirstOrDefault()"),
        ("chunk-sizes", "d.Ints.Chunk(7).Select(c => c.Length).Sum()"),
        ("chunk-flattened", "d.Ints.Chunk(10).SelectMany(c => c).ToArray()"),
        ("take-while-sum", "d.Ints.TakeWhile(x => x < 40).Sum()"),
        ("take-while-list", "d.List.TakeWhile(x => x >= 0).ToList()"),
        ("take-while-index", "d.Ints.TakeWhile((x, i) => i < 30).ToArray()"),
        ("skip-while-list", "d.Ints.SkipWhile(x => x < 40).ToList()"),
        ("skip-while-count", "d.List.SkipWhile(x => x < 40).Count()"),
        ("skip-last-sum", "d.Ints.SkipLast(3).Sum()"),
        ("skip-last-array", "d.List.SkipLast(10).ToArray()"),
        ("take-last-array", "d.Ints.TakeLast(10).ToArray()"),
        ("take-last-list", "d.List.TakeLast(10).ToList()"),
        ("default-first", "d.Ints.Where(x => x > 1000).DefaultIfEmpty().First()"),
        ("default-max", "d.Ints.Where(x => x > 20).DefaultIfEmpty(-1).Max()"),
        ("default-list", "d.List.Select(x => x * 2).DefaultIfEmpty().ToList()"),
        ("default-root-array", "d.List.DefaultIfEmpty().ToArray()"),
        ("default-root-list", "d.List.DefaultIfEmpty(3).ToList()"),
        ("default-root-contains", "d.List.DefaultIfEmpty().Contains(3)"),
        ("default-window", "d.List.Skip(3).DefaultIfEmpty().ToArray()"),
        ("default-contains", "d.Ints.Where(x => x > 20).DefaultIfEmpty().Contains(3)"),
        ("default-where", "d.Ints.DefaultIfEmpty().Where(x => x > 20).ToList()"),
        ("default-select-last", "d.Ints.DefaultIfEmpty(3).Select(x => x + 1).LastOrDefault()"),
        ("default-select", "d.List.DefaultIfEmpty().Select(x => x + 1).ToArray()"),
        ("index-count", "d.Ints.Index().Count()"),
        ("index-last", "d.List.Index().LastOrDefault()"),
        ("index-array", "d.Ints.Index().ToArray()"),
        ("index-list", "d.List.Index().ToList()"),
        ("index-window", "d.List.Skip(3).Index().ToArray()"),
        ("index-wrapped", "d.Ints.Concat(d.Other).Index().ToList()"),
        ("index-from-end", "d.Ints.Index().ElementAtOrDefault(^2)"),
        ("chunk-from-end", "d.List.Chunk(10).ElementAtOrDefault(^2)"),
        ("default-from-end", "d.Ints.Where(x => x > 3).DefaultIfEmpty().ElementAtOrDefault(^2)"),
        ("default-list-from-end", "d.List.DefaultIfEmpty().ElementAtOrDefault(^2)"),
        ("distinct-count", "d.Ints.Distinct().Count()"),
        ("distinct-words", "d.Words.Distinct().ToList()"),
        ("distinct-by", "d.Orders.DistinctBy(o => o.UserId).ToList()"),
        ("union-array", "d.Ints.Union(d.Other).ToArray()"),
        ("union-by-count", "d.Orders.UnionBy(d.More, o => o.Id).Count()"),
        ("union-by-list", "d.Orders.UnionBy(d.More, o => o.Id).ToList()"),
        ("except-list", "d.Ints.Except(d.Other).ToList()"),
        ("except-by-count", "d.Orders.ExceptBy(d.Other, o => o.Id).Count()"),
        ("except-by-list", "d.Orders.ExceptBy(d.Other, o => o.Id).ToList()"),
        ("intersect-count", "d.List.Intersect(d.Other).Count()"),
        ("intersect-by-array", "d.Orders.IntersectBy(d.Other, o => o.Id).ToArray()"),
        ("many-sum", "d.Orders.SelectMany(o => o.Items).Sum()"),
        ("many-list", "d.Orders.SelectMany(o => o.Items, (o, i) => o.Id + i).ToList()"),
        ("zip-list", "d.Ints.Zip(d.Other).ToList()"),
        ("zip-sum", "d.Ints.Zip(d.Other, (a, b) => a + b).Sum()"),
        ("group-count", "d.Orders.GroupBy(o => o.UserId).Count()"),
        ("group-list", "d.Orders.GroupBy(o => o.UserId).ToList()"),
        ("group-keys", "d.Words.GroupBy(w => w.Length).Select(g => g.Key).ToArray()"),
        ("group-element", "d.Orders.GroupBy(o => o.UserId, o => o.Total).ToArray()"),
        ("group-result", "d.Orders.GroupBy(o => o.UserId, (k, g) => k).ToList()"),
        ("group-filtered", "d.Orders.GroupBy(o => o.UserId).Where(g => g.Key > 2).ToList()"),
        ("join-sum", "d.Users.Join(d.Orders, u => u.Id, o => o.UserId, (u, o) => o.Total).Sum()"),
        ("join-list", "d.Users.Join(d.Orders, u => u.Id, o => o.UserId, (u, o) => o.Id).ToList()"),
        ("left-join-list", "d.Users.LeftJoin(d.Orders, u => u.Id, o => o.UserId, (u, o) => o == null ? 0 : o.Total)"
            + ".ToList()"),
        ("right-join-array", "d.Users.RightJoin(d.Orders, u => u.Id, o => o.UserId, (u, o) => o.Id).ToArray()"),
        ("group-join-list", "d.Users.GroupJoin(d.Orders, u => u.Id, o => o.UserId, (u, os) => u.Id).ToList()"),
        ("group-join-sum", "d.Users.GroupJoin(d.Orders, u => u.Id, o => o.UserId, (u, os) => u.Id).Sum()"),
        ("order-array", "d.Ints.Order().ToArray()"),
        ("order-by-list", "d.Orders.OrderByDescending(o => o.Total).ToList()"),
        ("order-then-first", "d.Orders.OrderBy(o => o.UserId).ThenBy(o => o.Total).FirstOrDefault()"),
        ("order-page", "d.Orders.OrderBy(o => o.Total).Skip(10).Take(5).ToList()"),
        ("order-descending-first", "d.Ints.OrderDescending().FirstOrDefault()"),
        ("skip-while-index", "d.List.SkipWhile((x, i) => i < 90).Sum()"),
        ("many-indexed", "d.Orders.SelectMany((o, i) => o.Items).Sum()"),
        ("many-indexed-result", "d.Orders.SelectMany((o, i) => o.Items, (o, x) => x).ToArray()"),
        ("zip-three", "d.Ints.Zip(d.Other, d.List).Count()"),
        ("distinct-comparer", "d.Words.Distinct(StringComparer.OrdinalIgnoreCase).Count()"),
        ("union-comparer", "d.Ints.Union(d.Other, EqualityComparer<int>.Default).ToArray()"),
        ("except-comparer", "d.Ints.Except(d.Other, EqualityComparer<int>.Default).ToList()"),
        ("intersect-comparer", "d.List.Intersect(d.Other, EqualityComparer<int>.Default).Count()"),
        ("group-comparer", "d.Words.GroupBy(w => w, StringComparer.OrdinalIgnoreCase).Count()"),
        ("group-element-result", "d.Orders.GroupBy(o => o.UserId, o => o.Total, (k, g) => k).ToArray()"),
        ("join-comparer",
            "d.Users.Join(d.Orders, u => u.Id, o => o.UserId, (u, o) => o.Id, EqualityComparer<int>.Default).Count()"),
        ("skip-last-filtered", "d.Ints.Where(x => x > 20).SkipLast(3).ToList()"),
        ("skip-last-nothing", "d.Ints.Where(x => x > 20).SkipLast(0).ToArray()"),
        ("skip-last-mapped", "d.List.Select(x => x + 1).SkipLast(3).LastOrDefault()"),
        // A predicate that throws: a frame more between it and the caller is more bytes than System.Linq takes.
        ("skip-last-throwing", "d.Ints.Where(Bad.Fail).SkipLast(0).Count()"),
    ];

    // Chains whose later calls allocate nothing at all: the answer is dropped, so that no box of it is counted.
    private static readonly string[] Free =
    [
        .. Behind(["d.Ints", "d.List"], ".TakeWhile(x => x < 40)", ".Count()", ".Sum()", ".First()", ".Any()"),
        .. Behind(["d.Ints", "d.List"], ".SkipWhile(x => x < 0)", ".Count()", ".Sum()", ".Last()"),
        .. Behind(["d.Ints", "d.List", "d.Ints.Where(x => x >= 0)"], ".SkipLast(3)", ".Count()", ".Sum()", ".First()"),
        .. Behind(["d.Ints", "d.List", "d.Ints.Where(x => x >= 0)"], ".TakeLast(3)", ".Count()", ".Sum()", ".Last()"),
        .. Behind(["d.Ints", "d.List"], ".Index()", ".Count()", ".Any()", ".First()", ".Last()",
            ".Where(t => t.Item > 3).Count()", ".Select(t => t.Index + t.Item).Sum()"),
        .. Behind(["d.Ints.Where(x => x > 20)", "d.List.Where(x => x > 20)"], ".DefaultIfEmpty()",
            ".First()", ".Count()", ".Any()", ".Sum()", ".Max()"),
        .. Behind(["d.List"], ".DefaultIfEmpty()", ".First()", ".Count()", ".Any()", ".Sum()", ".Max()"),
    ];

    private const string Driver = """
        using System;
        using System.Buffers;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;
        using System.Runtime.CompilerServices;

        // What a runtime sets up once for a type, whoever asks first, is set up before any chain is measured.
        ArrayPool<int>.Shared.Return(ArrayPool<int>.Shared.Rent(16));
        ArrayPool<string>.Shared.Return(ArrayPool<string>.Shared.Rent(16));
        ArrayPool<Order>.Shared.Return(ArrayPool<Order>.Shared.Rent(16));
        _ = EqualityComparer<int>.Default.Equals(1, 2);
        _ = EqualityComparer<string>.Default.Equals("a", "b");
        _ = Comparer<int>.Default.Compare(1, 2);

        var full = Data.Of(100);
        var none = Data.Of(0);
        var one = Data.Of(1);

        static class Measured
        {
            public static object? Sink;

            public static void Run(string name, Func<Data, object?> call, Data full, Data none, Data one)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                Sink = call(full);
                var first = GC.GetAllocatedBytesForCurrentThread() - before;
                var value = Digest(Sink);
                Console.WriteLine(name + " first|" + first);
                Console.WriteLine(name + " later|" + Later(call, full));
                Console.WriteLine(name + " none|" + Later(call, none));
                Console.WriteLine(name + " one|" + Later(call, one));
                value = value * 31 + Digest(call(full));
                value = value * 31 + Digest(call(none));
                value = value * 31 + Digest(call(one));
                Console.WriteLine(name + " value|" + Math.Abs(value % 1000000007));
            }

            private static long Later(Func<Data, object?> call, Data data)
            {
                for (var n = 0; n < 100; n++) Sink = call(data);
                var least = long.MaxValue;
                for (var n = 0; n < 20; n++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    Sink = call(data);
                    least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
                }

                return least;
            }

            private static long Digest(object? value)
            {
                switch (value)
                {
                    case null:
                        return -1;
                    case bool flag:
                        return flag ? 1 : 0;
                    case int number:
                        return number;
                    case string text:
                        long letters = text.Length;
                        foreach (var letter in text) letters = letters * 31 + letter;
                        return letters % 1000000007;
                    case Order order:
                        return order.Id * 31 + order.Total;
                    case IGrouping<int, Order> group:
                        return Digest(group.Key) * 31 + Elements(group);
                    case IGrouping<int, int> group:
                        return Digest(group.Key) * 31 + Elements(group);
                    case ITuple tuple:
                        long parts = tuple.Length;
                        for (var i = 0; i < tuple.Length; i++) parts = (parts * 31 + Digest(tuple[i])) % 1000000007;
                        return parts;
                    case IEnumerable all:
                        return Elements(all);
                    default:
                        throw new InvalidOperationException("no digest of " + value.GetType());
                }
            }

            private static long Elements(IEnumerable all)
            {
                long digest = 7;
                foreach (var item in all) digest = (digest * 31 + Digest(item)) % 1000000007;
                return digest;
            }
        }

        static class Bad
        {
            private static readonly InvalidOperationException Held = new("bad");

            public static bool Fail(int x) => x >= 0 ? throw Held : true;
        }

        sealed class User(int id)
        {
            public int Id => id;
        }

        sealed class Order(int id, int userId, int total)
        {
            public int Id => id;

            public int UserId => userId;

            public int Total => total;

            public int[] Items { get; } = { total, id };
        }

        sealed class Data
        {
            public required int[] Ints;
            public required List<int> List;
            public required int[] Other;
            public required string[] Words;
            public required User[] Users;
            public required List<Order> Orders;
            public required Order[] More;

            public static Data Of(int size)
            {
                var data = new Data
                {
                    Ints = new int[size],
                    List = new List<int>(size),
                    Other = new int[size == 0 ? 0 : 8],
                    Words = new string[size],
                    Users = new User[size == 0 ? 0 : size / 10 + 1],
                    Orders = new List<Order>(size),
                    More = new Order[size == 0 ? 0 : 8],
                };
                for (var i = 0; i < size; i++)
                {
                    data.Ints[i] = i * 37 % 101 % 50;
                    data.List.Add(data.Ints[i]);
                    data.Words[i] = "word-" + new string('x', i % 5) + i % 7;
                    data.Orders.Add(new Order(i, i % 9, i * 13 % 97));
                }

                for (var i = 0; i < data.Other.Length; i++) data.Other[i] = i * 3;
                for (var i = 0; i < data.Users.Length; i++) data.Users[i] = new User(i);
                for (var i = 0; i < data.More.Length; i++) data.More[i] = new Order(i * 25, i, i);
                return data;
            }
        }

        """;

    [Fact]
    public void EveryLaterOperatorChainOfTheseShapesIsIntercepted()
    {
        var run = Harness.Report(Program([]));

        var chains = ReportReader.Chains(run.Report);

        Assert.Empty(run.Result.Diagnostics);
        Assert.Equal(Cells.Length, chains.Length);
        Assert.All(chains, chain => Assert.True(chain.Outcome == "Intercepted", chain.ToString()));
    }

    [Theory]
    [InlineData("Release")]
    [InlineData("Debug")]
    public void ALaterOperatorAllocatesNoMoreThanSystemLinqOnItsFirstCallAndOnLaterCalls(string configuration)
    {
        // One build measures the chains that allocate nothing: an unintercepted one fails there by its iterator.
        string[] free = configuration == "Release" ? Free : [];
        var program = Program(free);
        var built = "-p:Configuration=" + configuration;

        var (linq, linqRun) = FreshRuns.Least(program, built, "-p:LinqLiteEnabled=false");
        var (generated, generatedRun) = FreshRuns.Least(program, built, "-p:LinqLiteEnabled=true");

        Assert.Empty(linqRun.GeneratedFiles);
        Assert.Equal(
            Cells.Select(cell => cell.Chain).Concat(free).Sum(Parity.Links),
            generatedRun.GeneratedFiles.Sum(text => text.Split("[InterceptsLocation(").Length - 1));
        Assert.Equal((Cells.Length + free.Length) * 5, linq.Count);
        Assert.Equal(linq.Keys.Order(), generated.Keys.Order());
        var different = linq.Keys.Where(row => row.EndsWith(" value", StringComparison.Ordinal)
            && linq[row] != generated[row]);
        Assert.Empty(different);
        var bytes = linq.Keys.Where(row => !row.EndsWith(" value", StringComparison.Ordinal)).ToList();
        string Compared(string row) => row + " generated " + generated[row] + " system.linq " + linq[row];
        TestContext.Current.TestOutputHelper?.WriteLine(string.Join(Environment.NewLine, bytes.Select(Compared)));
        var over = bytes.Where(row => generated[row] > linq[row]).Select(Compared).ToList();
        Assert.True(over.Count == 0, string.Join(Environment.NewLine, over));
        var kept = bytes.Where(row => row.StartsWith("free-", StringComparison.Ordinal)
            && !row.EndsWith(" first", StringComparison.Ordinal) && generated[row] != 0).Select(Compared);
        Assert.Empty(kept);
    }

    private static IEnumerable<string> Behind(string[] sources, string link, params string[] terminals) =>
        sources.SelectMany(source => terminals.Select(terminal => source + link + terminal));

    private static string Written(string chain) => chain.Contains("Bad.Fail", StringComparison.Ordinal)
        ? " { try { _ = " + chain + "; } catch (InvalidOperationException) { } return null; }"
        : " => " + chain + ";";

    // First and Last throw over nothing: those run only over data long enough to hold an element behind the link.
    private static string Dropped(string chain)
    {
        var throwing = chain.EndsWith(".First()", StringComparison.Ordinal)
            || chain.EndsWith(".Last()", StringComparison.Ordinal);
        return (throwing ? " { if (d.Ints.Length > 3) _ = " : " { _ = ") + chain + "; return null; }";
    }

    private static string Program(string[] free)
    {
        var text = new StringBuilder(Driver);
        var calls = new StringBuilder();
        var methods = new StringBuilder("\nstatic class Chains\n{\n");
        (string Name, string Body)[] written =
        [
            .. Cells.Select(cell => (cell.Name, Written(cell.Chain))),
            .. free.Select((chain, number) => ("free-" + number + " " + chain, Dropped(chain))),
        ];
        for (var i = 0; i < written.Length; i++)
        {
            calls.Append("Measured.Run(\"").Append(written[i].Name).Append("\", Chains.C").Append(i)
                .Append(", full, none, one);\n");
            methods.Append("    public static object? C").Append(i).Append("(Data d)").Append(written[i].Body)
                .Append('\n');
        }

        var marker = "static class Measured";
        var at = Driver.IndexOf(marker, StringComparison.Ordinal);
        return text.Insert(at, calls.Append('\n').ToString()).Append(methods).Append("}\n").ToString();
    }
}
