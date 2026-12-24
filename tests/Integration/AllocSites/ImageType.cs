using System.Collections.Immutable;

namespace LinqLite.Integration;

public sealed record ImageType(int Id, string Name, string Space, string Base, ImmutableArray<int> Methods);
