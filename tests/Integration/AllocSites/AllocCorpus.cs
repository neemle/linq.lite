using System.Collections.Immutable;

namespace LinqLite.Integration;

public sealed record AllocCorpus(
    string Source,
    ImmutableArray<CorpusGroup> Groups,
    ImmutableArray<NotCovered> NotCovered);
