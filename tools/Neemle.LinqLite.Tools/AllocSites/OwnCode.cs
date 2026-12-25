using System;
using System.Reflection.Metadata;

namespace Neemle.LinqLite.Tools;

internal sealed class OwnCode(IlImage image, string space)
{
    public bool Has(int type) =>
        type > 0 && (image.Types[type].Space == space
            || image.Types[type].Space.StartsWith(space + ".", StringComparison.Ordinal));

    public bool Declares(SigType type) =>
        !type.Definition.IsNil && type.Definition.Kind == HandleKind.TypeDefinition && Has(IlImage.Id(type.Definition));
}
