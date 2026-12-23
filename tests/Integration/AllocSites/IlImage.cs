using System.Collections.Immutable;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace LinqLite.Integration;

public sealed class IlImage : IDisposable
{
    private readonly PEReader _file;

    public IlImage(ImmutableArray<byte> image)
    {
        _file = new PEReader(image);
        Metadata = _file.GetMetadataReader();
        Types = Metadata.TypeDefinitions.Select(Type).ToDictionary(type => type.Id);
        Methods = Metadata.MethodDefinitions.Select(Method).ToDictionary(method => method.Id);
    }

    public MetadataReader Metadata { get; }

    public IReadOnlyDictionary<int, ImageType> Types { get; }

    public IReadOnlyDictionary<int, ImageMethod> Methods { get; }

    public static int Id(EntityHandle handle) => MetadataTokens.GetRowNumber(handle);

    public void Dispose() => _file.Dispose();

    private ImageType Type(TypeDefinitionHandle handle)
    {
        var type = Metadata.GetTypeDefinition(handle);
        var parent = type.BaseType;
        var parentName = parent.Kind switch
        {
            HandleKind.TypeReference => SignatureNames.Full(Metadata, (TypeReferenceHandle)parent),
            HandleKind.TypeDefinition when !parent.IsNil =>
                SignatureNames.Full(Metadata, (TypeDefinitionHandle)parent),
            _ => string.Empty,
        };
        return new ImageType(
            Id(handle),
            SignatureNames.Full(Metadata, handle),
            Space(type),
            parentName,
            [.. type.GetMethods().Select(method => Id(method))]);
    }

    private string Space(TypeDefinition type)
    {
        while (!type.GetDeclaringType().IsNil)
        {
            type = Metadata.GetTypeDefinition(type.GetDeclaringType());
        }

        return Metadata.GetString(type.Namespace);
    }

    private ImageMethod Method(MethodDefinitionHandle handle)
    {
        var method = Metadata.GetMethodDefinition(handle);
        var body = method.RelativeVirtualAddress == 0 ? null : _file.GetMethodBody(method.RelativeVirtualAddress);
        return new ImageMethod(
            Id(handle),
            Id(method.GetDeclaringType()),
            Metadata.GetString(method.Name),
            method.Attributes,
            body is null
                ? new MethodIl([], [])
                : new MethodIl(IlReader.Read(body.GetILReader()), body.ExceptionRegions));
    }
}
