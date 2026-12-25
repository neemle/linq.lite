namespace Neemle.LinqLite.Tools;

// What holds on one call path from a chain method to a point: every fact of the path, none of another path.
internal sealed record PathFacts(bool InLoop, bool ThrowOnly, bool Caught, Guard Guard)
{
    public static PathFacts Entry { get; } = new(false, false, false, Guard.Unconditional);

    public PathFacts Then(BlockFlags at) => new(
        InLoop || at.InLoop,
        ThrowOnly || at.ThrowOnly,
        Caught || at.Caught,
        Under(at));

    // A throw below a call whose handler can return is no throw-only path.
    public SiteFacts Site(BlockFlags at, string created) => new(
        InLoop || at.InLoop,
        (ThrowOnly || at.ThrowOnly) && !Caught,
        Under(at).For(created));

    private Guard Under(BlockFlags at) => at.Guard == Guard.Unconditional ? Guard : at.Guard;
}
