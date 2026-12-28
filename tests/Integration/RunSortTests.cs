using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RunSortTests
{
    // Every element prints its own number, so both the order of the keys and the order of equal keys show.
    private const string Types = """

        sealed class Item<TKey>(int id, TKey key)
        {
            public int Id => id;
            public TKey Key => key;
            public override string ToString() => id + ":" + key;
        }

        enum Signed : long { Low = long.MinValue, None = 0, High = long.MaxValue }

        enum Wide : ulong { None = 0, High = ulong.MaxValue }

        static class Of
        {
            public static string Every<TKey>(TKey[] keys, Func<Item<TKey>[], IEnumerable<Item<TKey>>> chain)
            {
                var text = new System.Text.StringBuilder();
                foreach (var count in new[] { 0, 1, 2, 3, 17, 1000 })
                    for (var shape = 0; shape < 5; shape++)
                        text.Append(string.Join(",", chain(Made(count, keys, shape)))).Append(';');
                return text.ToString();
            }

            // Scattered, all equal, two alternating, already ascending, already descending.
            private static Item<TKey>[] Made<TKey>(int count, TKey[] keys, int shape)
            {
                var taken = new TKey[count];
                for (var at = 0; at < count; at++)
                    taken[at] = keys[shape == 1 ? 0 : shape == 2 ? at % 2 : (at * 7 + at / 11) % keys.Length];
                if (shape >= 3) Array.Sort(taken);
                if (shape == 4) Array.Reverse(taken);
                var made = new Item<TKey>[count];
                for (var at = 0; at < count; at++) made[at] = new Item<TKey>(at, taken[at]);
                return made;
            }
        }

        """;

    private static readonly (string Type, string Keys)[] Rows =
    [
        ("long", "0L, long.MinValue, long.MaxValue, -1L, 1L, 4294967296L, -4294967296L"),
        ("ulong", "0UL, ulong.MaxValue, 9223372036854775808UL, 9223372036854775807UL, 1UL"),
        ("Signed", "Signed.None, Signed.Low, Signed.High, (Signed)(-7), (Signed)7"),
        ("Wide", "Wide.None, Wide.High, (Wide)9223372036854775808UL, (Wide)5"),
        ("DateTime", "new DateTime(2000, 1, 1), DateTime.MaxValue, DateTime.MinValue, "
            + "new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(1999, 12, 31)"),
        ("DateTimeOffset", "new DateTimeOffset(2000, 1, 1, 1, 0, 0, TimeSpan.FromHours(1)), DateTimeOffset.MaxValue, "
            + "DateTimeOffset.MinValue, new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero)"),
        ("TimeSpan", "TimeSpan.Zero, TimeSpan.MinValue, TimeSpan.MaxValue, TimeSpan.FromTicks(-1), "
            + "TimeSpan.FromTicks(1)"),
        ("TimeOnly", "new TimeOnly(12, 0), TimeOnly.MinValue, TimeOnly.MaxValue, new TimeOnly(0, 0, 1)"),
        ("double", "0.0, -0.0, double.NaN, BitConverter.Int64BitsToDouble(0x7FF8000000000001L), "
            + "double.PositiveInfinity, double.NegativeInfinity, double.MaxValue, double.MinValue, "
            + "double.Epsilon, -double.Epsilon, 1.5, -1.5"),
        ("decimal", "0m, -0.0m, 1.0m, 1.00m, -1m, decimal.MaxValue, decimal.MinValue, 0.0000000000000000000000000001m"),
    ];

    [Fact]
    public void OrderOfEveryKindOfElementAnswersAsSystemLinqDoes()
    {
        var chains = new[]
        {
            "new int[] { 2, -1, 2, int.MinValue }.Order().ToArray()",
            "new Signed[] { Signed.High, Signed.Low, Signed.None }.OrderDescending().ToArray()",
            "new bool[] { true, false, true }.Order().ToArray()",
            "new nint[] { 3, -3, 0 }.Order().ToArray()",
            "new Int128[] { 3, -3, 0 }.OrderDescending().ToList()",
            "new double[] { 0.0, -0.0, double.NaN, -1, 0.0, -0.0 }.Order().ToArray()",
            "new decimal[] { 1.00m, 1.0m, -1m, 1.000m }.OrderDescending().ToArray()",
        };

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains) + Types, "Order");
    }

    // A thread's first thread static and Type.GetTypeCode each take bytes System.Linq does not take.
    [Theory]
    [InlineData("new int[] { 1 }.Order()")]
    [InlineData("new int[] { 1 }.OrderByDescending(x => x)")]
    [InlineData("new long[] { 1 }.OrderBy(x => x)")]
    public void TheSortingTypeKeepsNoThreadStaticAndAsksForNoTypeCode(string chain)
    {
        var result = Harness.Run(LaterOperatorPrograms.Wrap([chain + ".ToArray()"]) + Types);

        Assert.Empty(result.Diagnostics);
        var text = string.Concat(result.GeneratedSources);
        Assert.Contains("class Ordering", text, StringComparison.Ordinal);
        Assert.DoesNotContain("ThreadStatic", text, StringComparison.Ordinal);
        Assert.DoesNotContain("GetTypeCode", text, StringComparison.Ordinal);
    }

    public static TheoryData<string, string> Keys()
    {
        var data = new TheoryData<string, string>();
        foreach (var (type, keys) in Rows)
        {
            data.Add(type, keys);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void WideQuietKeysSortAsSystemLinqSortsThemInBothDirections(string type, string keys)
    {
        var chains = new[] { "OrderBy", "OrderByDescending" }.SelectMany(order => new[]
        {
            "items." + order + "(x => x.Key).ToArray()",
            "items." + order + "(x => x.Key).ToList()",
            "items." + order + "(x => x.Key).Where(x => true).ToArray()",
            "items." + order + "(x => x.Key).Select(x => x).ToList()",
            "items." + order + "(x => { if (items.Length < 4) Console.Write(x.Id); return x.Key; }).ToArray()",
        }).Select(chain => "Of.Every(new " + type + "[] { " + keys + " }, items => " + chain + ")");

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains) + Types, "OrderBy");
    }

    [Theory]
    [InlineData("long", "OrderBy(x => x.Key)", false)]
    [InlineData("ulong", "OrderByDescending(x => x.Key)", false)]
    [InlineData("Wide", "OrderBy(x => x.Key)", false)]
    [InlineData("DateTime", "OrderBy(x => x.Key)", false)]
    [InlineData("double", "OrderByDescending(x => x.Key)", false)]
    [InlineData("decimal", "OrderBy(x => x.Key)", false)]
    [InlineData("string", "OrderBy(x => x.Key)", true)]
    [InlineData("long?", "OrderBy(x => x.Key)", true)]
    [InlineData("Guid", "OrderBy(x => x.Key)", true)]
    [InlineData("long", "OrderBy(x => x.Key, Comparer<long>.Default)", true)]
    [InlineData("long", "OrderBy(x => x.Key).ThenBy(x => x.Id)", true)]
    public void OnlyOneWideQuietKeyWithoutAComparerIsSortedWithoutADelegate(string type, string order, bool delegated)
    {
        var chain = "Of.Every(new " + type + "[] { default! }, items => items." + order + ".ToArray())";

        var result = Harness.Run(LaterOperatorPrograms.Wrap([chain]) + Types);

        Assert.Empty(result.Diagnostics);
        Assert.Equal(
            delegated, result.GeneratedSources.Any(text => text.Contains(".Sorting()", StringComparison.Ordinal)));
    }
}
