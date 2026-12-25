using System.Collections.Immutable;
using System.Reflection.Metadata;

namespace Neemle.LinqLite.Tools;

internal sealed record MethodIl(
    ImmutableArray<IlInstruction> Code,
    ImmutableArray<ExceptionRegion> Regions,
    ImmutableArray<SigType> Arguments,
    ImmutableArray<SigType> Locals);
