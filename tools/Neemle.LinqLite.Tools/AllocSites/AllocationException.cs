namespace Neemle.LinqLite.Tools;

internal sealed record AllocationException(
    string Name,
    SiteSubject What,
    CellSet Where,
    SiteFacts How,
    string Reason)
{
    public bool Allows(Cell cell, FoundSite site) =>
        !site.Unclassified && Where.Contains(cell) && What == site.What && How == site.How;
}
