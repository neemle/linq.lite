using System.Collections.Immutable;

namespace LinqLite.Integration;

public sealed record ScanModel(
    ImmutableArray<ScanGroup> Groups,
    ImmutableArray<string> Unknown,
    ImmutableArray<NotCovered> NotCovered);
