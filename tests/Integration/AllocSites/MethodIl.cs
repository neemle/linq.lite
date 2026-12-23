using System.Collections.Immutable;
using System.Reflection.Metadata;

namespace LinqLite.Integration;

public sealed record MethodIl(ImmutableArray<IlInstruction> Code, ImmutableArray<ExceptionRegion> Regions);
