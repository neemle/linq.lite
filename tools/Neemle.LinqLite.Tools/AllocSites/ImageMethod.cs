using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;

namespace Neemle.LinqLite.Tools;

internal sealed record ImageMethod(int Id, int Type, string Name, MethodAttributes Attributes, MethodIl Il)
{
    public ImmutableArray<IlInstruction> Code => Il.Code;

    public ImmutableArray<ExceptionRegion> Regions => Il.Regions;

    public bool IsVirtual => (Attributes & MethodAttributes.Virtual) != 0;
}
