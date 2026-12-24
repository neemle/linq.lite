namespace LinqLite.Integration;

public sealed record Explanation(
    string Name,
    SiteShape Shape,
    string Reason,
    Guard? Guard = null,
    bool ThrowOnly = false)
{
    public bool Matches(LocalSite site, BlockFlags flags) =>
        Shape.Fits(site)
        && flags.InLoop == Shape.PerElement
        && (Guard is null || Guard == flags.Guard)
        && (!ThrowOnly || flags.ThrowOnly);
}
