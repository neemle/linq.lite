namespace LinqLite.Integration;

public sealed record FoundSite(LocalSite Site, string Method, BlockFlags Flags, string Path, string Entry);
