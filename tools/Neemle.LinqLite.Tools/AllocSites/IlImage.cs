using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace Neemle.LinqLite.Tools;

internal sealed class IlImage : IDisposable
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
        return new ImageMethod(
            Id(handle),
            Id(method.GetDeclaringType()),
            Metadata.GetString(method.Name),
            method.Attributes,
            Body(method));
    }

    private MethodIl Body(MethodDefinition method)
    {
        if (method.RelativeVirtualAddress == 0)
        {
            return new MethodIl([], [], [], []);
        }

        var body = _file.GetMethodBody(method.RelativeVirtualAddress);
        return new MethodIl(
            IlReader.Read(body.GetILReader()),
            body.ExceptionRegions,
            Arguments(method),
            Locals(body.LocalSignature));
    }

    private ImmutableArray<SigType> Arguments(MethodDefinition method)
    {
        var declared = method.DecodeSignature(SignatureNames.Instance, []).ParameterTypes;
        if ((method.Attributes & MethodAttributes.Static) != 0)
        {
            return declared;
        }

        var owner = Metadata.GetTypeDefinition(method.GetDeclaringType());
        var name = SignatureNames.Full(Metadata, method.GetDeclaringType());
        return declared.Insert(0, new SigType(name, !IsStruct(owner), method.GetDeclaringType()));
    }

    private bool IsStruct(TypeDefinition type) =>
        type.BaseType.Kind == HandleKind.TypeReference
        && SignatureNames.Full(Metadata, (TypeReferenceHandle)type.BaseType) is "System.ValueType" or "System.Enum";

    private ImmutableArray<SigType> Locals(StandaloneSignatureHandle handle) => handle.IsNil
        ? []
        : Metadata.GetStandaloneSignature(handle).DecodeLocalSignature(SignatureNames.Instance, []);
}
