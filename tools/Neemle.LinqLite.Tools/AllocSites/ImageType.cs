using System.Collections.Immutable;

namespace Neemle.LinqLite.Tools;

internal sealed record ImageType(int Id, string Name, string Space, string Base, ImmutableArray<int> Methods);
