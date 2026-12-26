using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

internal static class FunctionTypes
{
    public static IEnumerable<ITypeSymbol> Of(IFunctionPointerTypeSymbol function) =>
        function.Signature.Parameters.Select(parameter => parameter.Type).Append(function.Signature.ReturnType);
}
