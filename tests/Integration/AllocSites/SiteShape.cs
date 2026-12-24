namespace LinqLite.Integration;

public sealed record SiteShape(SiteKind Kind, TypeCategory Category, string Subject = "", bool PerElement = false)
{
    public bool Fits(LocalSite site) =>
        site.Kind == Kind && site.Category == Category
        && (Subject.Length == 0 || site.Subject == Subject
            || (Subject.EndsWith("::", StringComparison.Ordinal)
                && site.Subject.StartsWith(Subject, StringComparison.Ordinal)));
}
