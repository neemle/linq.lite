namespace LinqLite.Integration.Tests;

// An element type of a random chain: its spelling, the maker of its values and whether it is a reference type.
internal sealed record RandomChainType(string Name, string Maker, bool Reference = false)
{
    public static readonly RandomChainType Int = new("int", "I");

    public static readonly RandomChainType[] All =
    [
        Int, new("long", "L"), new("double", "D"), new("int?", "N"), new("string", "S", true), new("Box", "B", true),
        new("Pair", "P"),
    ];

    public string Make => "Mk." + Maker;

    // What a terminal that may find nothing hands back.
    public RandomChainType Maybe() => Reference && !Name.EndsWith('?') ? this with { Name = Name + "?" } : this;

    public RandomChainType Sure() => Reference && Name.EndsWith('?') ? this with { Name = Name[..^1] } : this;
}
