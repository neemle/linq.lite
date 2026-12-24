using Microsoft.CodeAnalysis;

namespace LinqLite.Integration;

public sealed class CompilationTypeFacts(Compilation compilation) : ITypeFacts
{
    public bool IsValueType(string name) => Symbol(name)?.IsValueType == true;

    public bool IsDelegate(string name) => Symbol(name)?.TypeKind == TypeKind.Delegate;

    public bool IsException(string name)
    {
        for (var type = Symbol(name); type is not null; type = type.BaseType)
        {
            if (type.ToDisplayString() == "System.Exception")
            {
                return true;
            }
        }

        return false;
    }

    private INamedTypeSymbol? Symbol(string name) =>
        compilation.GetTypesByMetadataName(name).FirstOrDefault();
}
