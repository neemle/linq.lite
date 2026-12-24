using System.Collections.Immutable;

namespace LinqLite.Integration;

public sealed record WalkResult(ImmutableArray<FoundSite> Sites, ImmutableArray<string> Unknown);
