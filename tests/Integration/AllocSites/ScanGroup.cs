using System.Collections.Immutable;

namespace LinqLite.Integration;

public sealed record ScanGroup(CorpusGroup Group, ImmutableArray<FoundSite> Sites);
