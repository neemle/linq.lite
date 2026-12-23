namespace LinqLite.Integration.Tests;

internal sealed record AggregatePath(
    string Name,
    int Elements,
    bool Rejects = false,
    int Missing = AggregatePath.Nothing,
    int Throws = AggregatePath.Nothing,
    int Changes = AggregatePath.Nothing)
{
    public const int Nothing = -2;

    public const int Source = -1;

    public const int Terminal = 100;

    public const int Result = 101;

    public const int SeedExpression = 102;

    private const int Links = 4;

    public static readonly AggregatePath[] All =
    [
        new("answered", 3),
        new("answered one", 1),
        new("answered many", 100),
        new("empty", 0),
        new("none kept", 3, Rejects: true),
        new("null root", 3, Missing: Source),
        new("null func", 3, Missing: Terminal),
        new("null func over nothing", 0, Missing: Terminal),
        new("null result selector", 3, Missing: Result),
        new("func throws", 8, Throws: Terminal),
        new("result selector throws", 3, Throws: Result),
        new("seed throws then the next call", 3, Throws: SeedExpression),
        new("seed throws then the next call over nothing", 0, Throws: SeedExpression),
        new("list changed by func", 3, Changes: Terminal),
        .. from at in Enumerable.Range(0, Links)
           from path in new[]
           {
               new AggregatePath("null lambda at " + at, 3, Missing: at),
               new AggregatePath("throws on the third element at " + at, 3, Throws: at),
               new AggregatePath("list changed by the lambda at " + at, 3, Changes: at),
           }
           select path,
    ];
}
