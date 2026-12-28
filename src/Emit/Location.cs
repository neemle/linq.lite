namespace LinqLite.Emit;

public sealed record Location(int Version, string Data, string Display, SiteKind Kind = SiteKind.Call);
