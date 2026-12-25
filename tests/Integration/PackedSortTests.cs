using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class PackedSortTests
{
    // Every element prints its own number, so both the order of the keys and the order of equal keys show.
    private const string Types = """

        sealed class Item<TKey>(int id, TKey key)
        {
            public TKey Key => key;
            public override string ToString() => id + ":" + key;
        }

        enum Signed : sbyte { Low = sbyte.MinValue, None = 0, High = sbyte.MaxValue }

        enum Wide : uint { None = 0, High = uint.MaxValue }

        static class Of
        {
            public static Item<TKey>[] All<TKey>(int count, TKey[] keys)
            {
                var made = new Item<TKey>[count];
                for (var at = 0; at < count; at++) made[at] = new Item<TKey>(at, keys[at * 7 % keys.Length]);
                return made;
            }
        }

        """;

    private static readonly (string Type, string Keys)[] Narrow =
    [
        ("bool", "true, false, false"),
        ("byte", "0, 255, 128, 127, 1"),
        ("sbyte", "0, -128, 127, -1, 1"),
        ("char", "'a', '\\uFFFF', '\\0', 'A'"),
        ("short", "0, short.MinValue, short.MaxValue, -1, 1"),
        ("ushort", "0, ushort.MaxValue, 32768, 32767"),
        ("int", "0, int.MinValue, int.MaxValue, -1, 1"),
        ("uint", "0u, uint.MaxValue, 2147483648u, 2147483647u"),
        ("Signed", "Signed.None, Signed.Low, Signed.High, (Signed)(-7), (Signed)7"),
        ("Wide", "Wide.None, Wide.High, (Wide)2147483648u, (Wide)5"),
    ];

    private static readonly int[] Counts = [0, 1, 2, 3, 17, 1000, 10000];

    public static TheoryData<int> Sizes() => [.. Counts];

    [Theory]
    [MemberData(nameof(Sizes))]
    public void NarrowKeysSortAsSystemLinqSortsThemInBothDirections(int count)
    {
        var chains = Narrow.SelectMany(row => new[] { "OrderBy", "OrderByDescending" }.SelectMany(order => new[]
        {
            Source(row, count) + "." + order + "(x => x.Key).ToArray()",
            Source(row, count) + "." + order + "(x => x.Key).ToList()",
            Source(row, count) + "." + order + "(x => x.Key).Where(x => true).ToArray()",
            Source(row, count) + "." + order + "(x => x.Key).Select(x => x).ToList()",
        }));

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains) + Types, "OrderBy");
    }

    [Theory]
    [InlineData("int", true)]
    [InlineData("uint", true)]
    [InlineData("Wide", true)]
    [InlineData("bool", false)]
    [InlineData("byte", false)]
    [InlineData("sbyte", false)]
    [InlineData("char", false)]
    [InlineData("short", false)]
    [InlineData("ushort", false)]
    [InlineData("Signed", false)]
    [InlineData("long", false)]
    [InlineData("string", false)]
    [InlineData("double", false)]
    [InlineData("int?", false)]
    public void OnlyAQuietKeyOfThirtyTwoBitsIsSortedPacked(string type, bool packed)
    {
        var chain = "Of.All(3, new " + type + "[] { default }).OrderBy(x => x.Key).ToArray()";

        var result = Harness.Run(LaterOperatorPrograms.Wrap([chain]) + Types);

        Assert.Equal(packed, result.GeneratedSources.Any(text => text.Contains("packed", StringComparison.Ordinal)));
    }

    private static string Source((string Type, string Keys) row, int count) =>
        "Of.All(" + count + ", new " + row.Type + "[] { " + row.Keys + " })";
}
