using System.Globalization;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

// A consumer before C# 14 or 11 builds the shapes that broke its build and answers as System.Linq: a mapped
// list or array of an interface-typed source (LINQ-650), Min and Max of a nullable number (LINQ-651) and the
// chains that fill the growing buffer (LINQ-654).
public sealed class LanguageVersionConsumerTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        internal sealed class Item
        {
            public int Id;
            public int? Stock;
            public long? Huge;
            public float? Weight;
            public double? Score;
            public decimal? Price;
        }

        internal static class Program
        {
            private static void Main()
            {
                foreach (var length in new[] { 0, 1, 4 })
                {
                    var items = new Item[length];
                    var none = new Item[length];
                    for (var i = 0; i < length; i++)
                    {
                        none[i] = new Item { Id = i };
                        items[i] = i == 1 ? new Item { Id = i } : new Item
                        {
                            Id = i, Stock = 7 - i, Huge = i * 3, Weight = i == 2 ? float.NaN : i,
                            Score = -i, Price = i + 0.5m,
                        };
                    }

                    Run(items);
                    Run(none);
                }

                Run(null);

                var many = new int[60];
                for (var i = 0; i < many.Length; i++)
                {
                    many[i] = i;
                }

                Show(() => string.Join(",", many.Where(x => x % 7 != 0).ToArray()));
                Show(() => string.Join(",", many.Where(x => x % 7 != 0).ToList()));
                Show(() => string.Join(",", many.Concat(many).Skip(3).ToArray()));
                Show(() => string.Join(",", many.Concat(many).Take(70).ToList()));
                Show(() => string.Join(",", Kept(many, x => x % 2 == 0)));
            }

            private static List<T> Kept<T>(T[] items, Func<T, bool> kept) => items.Where(kept).ToList();

            private static string Ids(IEnumerable<Item> items) => string.Join(",", items.Select(x => x.Id));

            private static void Run(Item[] array)
            {
                var list = array == null ? null : new List<Item>(array);
                Show(() => Lines(ReadOnly(array)) + Lines(ReadOnly(list)));
                Show(() => Lines(Listed(array)) + Lines(Listed(list)));
                Show(() => Lines(Collected(array)) + Lines(Collected(list)));
                Show(() => Lines(Counted(array)) + Lines(Counted(list)));
                Show(() => list.Max(x => x.Stock));
                Show(() => array.Min(x => x.Stock));
                Show(() => list.Max(x => x.Huge));
                Show(() => array.Min(x => x.Huge));
                Show(() => list.Max(x => x.Weight));
                Show(() => array.Min(x => x.Weight));
                Show(() => list.Max(x => x.Score));
                Show(() => array.Min(x => x.Score));
                Show(() => list.Max(x => x.Price));
                Show(() => array.Min(x => x.Price));
                Show(() => list.Select(x => x.Stock).Max());
                Show(() => array.Select(x => x.Huge).Min());
                Show(() => list.Select(x => x.Weight).Min());
                Show(() => array.Select(x => x.Score).Max());
                Show(() => list.Select(x => x.Price).Min());
                Show(() => list.Where(x => x.Id > 0).Min(x => x.Stock));
                Show(() => array.Where(x => x.Id > 0).Max(x => x.Price));
                Show(() => array.Max(x => x.Id > 1 ? (int?)x.Id : null));
                Show(() => Ids(array.Where(x => x.Id > 0).ToArray()));
                Show(() => Ids(list.Where(x => x.Id > 0).ToList()));
            }

            private static IEnumerable<int> ReadOnly(IReadOnlyList<Item> a) =>
                a.Select(x => Seen(x.Id)).ToList().Concat(a.Select(x => Seen(x.Id + 1)).ToArray());

            private static IEnumerable<int> Listed(IList<Item> a) =>
                a.Select(x => Seen(x.Id)).ToList().Concat(a.Select(x => Seen(x.Id + 1)).ToArray());

            private static IEnumerable<int> Collected(ICollection<Item> a) =>
                a.Select(x => Seen(x.Id)).ToList().Concat(a.Select(x => Seen(x.Id + 1)).ToArray());

            private static IEnumerable<int> Counted(IReadOnlyCollection<Item> a) =>
                a.Select(x => Seen(x.Id)).ToList().Concat(a.Select(x => Seen(x.Id + 1)).ToArray());

            private static string Lines(IEnumerable<int> values) => string.Join(",", values) + ";";

            private static int Seen(int x)
            {
                Console.Write("s" + x + " ");
                return x;
            }

            private static void Show<T>(Func<T> call)
            {
                try
                {
                    var value = call();
                    Console.WriteLine(value == null ? "null" : value.ToString());
                }
                catch (ArgumentNullException e) { Console.WriteLine(e.GetType().Name + " " + e.ParamName); }
                catch (InvalidOperationException e) { Console.WriteLine(e.GetType().Name); }
            }
        }
        """;

    private static readonly string Intercepted = "\"ruleId\": \"" + ReportDescriptors.InterceptedId + "\"";

    // Each line: the chain, the length, the items it made and the bytes one call of it allocated after warming up.
    private const string Buffered = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        internal static class Program
        {
            private static void Main()
            {
                foreach (var length in new[] { 0, 1, 5, 8, 9, 24, 57, 1000, 5000 })
                {
                    var array = Enumerable.Range(1, length).ToArray();
                    var list = new List<int>(array);
                    Measure("where-array", length, () => array.Where(x => x % 7 != 0).ToArray().Length);
                    Measure("where-list", length, () => array.Where(x => x % 7 != 0).ToList().Count);
                    Measure("list-where-select", length, () => list.Where(x => x > 1).Select(x => x * 2)
                        .ToArray().Length);
                    Measure("concat-skip", length, () => array.Concat(array).Skip(3).ToArray().Length);
                    Measure("concat-take", length, () => array.Concat(array).Take(70).ToList().Count);
                    Measure("generic", length, () => Kept(array, x => x % 2 == 0).Count);
                }
            }

            private static List<T> Kept<T>(T[] items, Func<T, bool> kept) => items.Where(kept).ToList();

            private static void Measure(string name, int length, Func<int> chain)
            {
                var made = 0;
                for (var warm = 0; warm < 8; warm++)
                {
                    made = chain();
                }

                var before = GC.GetAllocatedBytesForCurrentThread();
                made = chain();
                var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                Console.WriteLine(name + " " + length + " " + made + " " + bytes);
            }
        }
        """;

    // The buffered chains allocate no more than System.Linq does, where the builder is written for an older
    // language too (LINQ-654).
    [Theory]
    [InlineData("7.3")]
    [InlineData("10")]
    [InlineData("11")]
    public void TheBufferedChainsAllocateNoMoreThanSystemLinq(string version)
    {
        string[] properties =
        [
            "-p:LangVersion=" + version, "-p:ImplicitUsings=disable", "-p:Nullable=disable",
            "-p:Configuration=Release", "-p:TieredCompilation=false",
        ];

        var off = ConsumerBuild.Run(Buffered, [.. properties, "-p:LinqLiteEnabled=false"]);
        var on = ConsumerBuild.Run(Buffered, properties);

        Assert.True(off.ExitCode == 0, off.BuildLog + off.Output);
        Assert.True(on.ExitCode == 0, on.BuildLog + on.Output);
        Assert.Contains("0 Warning(s)", on.BuildLog, StringComparison.Ordinal);
        Assert.InRange(OffAndOn.Lines(on, Intercepted), 6, int.MaxValue);
        var (reference, generated) = (Measured(off.Output), Measured(on.Output));
        Assert.Equal(54, reference.Count);
        Assert.Equal(reference.Select(row => row.Answer), generated.Select(row => row.Answer));
        Assert.All(generated.Zip(reference), pair => Assert.True(
            pair.First.Bytes <= pair.Second.Bytes,
            pair.First.Answer + ": " + pair.First.Bytes + " bytes, System.Linq " + pair.Second.Bytes));
    }

    private static List<(string Answer, long Bytes)> Measured(string output) =>
    [
        .. output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.TrimEnd('\r'))
            .Select(line => (line[..line.LastIndexOf(' ')],
                long.Parse(line[(line.LastIndexOf(' ') + 1)..], CultureInfo.InvariantCulture))),
    ];

    // The 18 extremes and the 7 buffered chains are intercepted at every version; the 8 mapped lists and arrays from
    // C# 11 on, before which they stay on System.Linq.
    [Theory]
    [InlineData("7.3", 25)]
    [InlineData("8", 25)]
    [InlineData("9", 25)]
    [InlineData("10", 25)]
    [InlineData("11", 33)]
    [InlineData("12", 33)]
    [InlineData("13", 33)]
    [InlineData("14", 33)]
    public void TheChainsBuildAndAnswerAsSystemLinq(string version, int intercepted)
    {
        var result = OffAndOn.Run(
            Program, "-p:LangVersion=" + version, "-p:ImplicitUsings=disable", "-p:Nullable=disable");

        Assert.InRange(OffAndOn.Lines(result, Intercepted), intercepted, int.MaxValue);
    }
}
