namespace LinqLite.Integration.Tests;

// What a random chain starts at. In the texts, {T} is the element type and {items} its values in a new array.
internal sealed record RandomChainSource(string Parameter, string Build, string Root, bool OnlyInts = false)
{
    public static readonly RandomChainSource Array = new("{T}[]", "{items}", "s");

    private static readonly (int Weight, RandomChainSource Source)[] All =
    [
        (35, Array),
        (30, new("List<{T}>", "Mk.Filled({items})", "s")),
        (8, new("Seq<{T}>", "new Seq<{T}>({items})", "s")),
        (6, new("Listing<{T}>", "new Listing<{T}>({items})", "s")),
        (2, new("IEnumerable<{T}>", "{items}", "s")),
        (4, new("HashSet<{T}>", "new HashSet<{T}>({items})", "s")),
        (4, new("Queue<{T}>", "new Queue<{T}>({items})", "s")),
        (6, new("int[]", "codes", "Enumerable.Range(-2, n)", true)),
        (6, new("{T}[]", "{items}", "Enumerable.Repeat({make}(3), n)")),
    ];

    public static RandomChainSource Draw(Random random) =>
        Weighted.Pick(All, random);
}
