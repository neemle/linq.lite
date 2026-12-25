using System.Collections.Immutable;
using System.Linq;
using System.Reflection.Metadata;

namespace Neemle.LinqLite.Tools;

internal sealed class SignatureNames : ISignatureTypeProvider<SigType, ImmutableArray<string>>
{
    private const byte ClassKind = 0x12;

    public static SignatureNames Instance { get; } = new();

    public static string Full(MetadataReader reader, TypeDefinitionHandle handle)
    {
        var type = reader.GetTypeDefinition(handle);
        var outer = type.GetDeclaringType();
        var name = reader.GetString(type.Name);
        return outer.IsNil ? Joined(reader.GetString(type.Namespace), name) : Full(reader, outer) + "+" + name;
    }

    public static string Full(MetadataReader reader, TypeReferenceHandle handle)
    {
        var type = reader.GetTypeReference(handle);
        var name = reader.GetString(type.Name);
        return type.ResolutionScope.Kind == HandleKind.TypeReference
            ? Full(reader, (TypeReferenceHandle)type.ResolutionScope) + "+" + name
            : Joined(reader.GetString(type.Namespace), name);
    }

    public SigType GetPrimitiveType(PrimitiveTypeCode typeCode) =>
        new("System." + typeCode, typeCode is PrimitiveTypeCode.String or PrimitiveTypeCode.Object, default);

    public SigType GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind) =>
        new(Full(reader, handle), rawTypeKind == ClassKind, handle);

    public SigType GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind) =>
        new(Full(reader, handle), rawTypeKind == ClassKind, handle);

    public SigType GetTypeFromSpecification(
        MetadataReader reader,
        ImmutableArray<string> genericContext,
        TypeSpecificationHandle handle,
        byte rawTypeKind) =>
        reader.GetTypeSpecification(handle).DecodeSignature(this, genericContext);

    public SigType GetGenericInstantiation(SigType genericType, ImmutableArray<SigType> typeArguments) =>
        genericType with { Name = genericType.Name + "<" + string.Join(",", typeArguments.Select(t => t.Name)) + ">" };

    public SigType GetGenericTypeParameter(ImmutableArray<string> genericContext, int index) =>
        new(index < genericContext.Length ? genericContext[index] : "!" + index, false, default);

    public SigType GetGenericMethodParameter(ImmutableArray<string> genericContext, int index) =>
        new("!!" + index, false, default);

    public SigType GetSZArrayType(SigType elementType) => new(elementType.Name + "[]", true, default);

    public SigType GetArrayType(SigType elementType, ArrayShape shape) =>
        new(elementType.Name + "[" + new string(',', shape.Rank - 1) + "]", true, default);

    public SigType GetByReferenceType(SigType elementType) => new(elementType.Name + "&", false, default);

    public SigType GetPointerType(SigType elementType) => new(elementType.Name + "*", false, default);

    public SigType GetPinnedType(SigType elementType) => elementType;

    public SigType GetModifiedType(SigType modifier, SigType unmodifiedType, bool isRequired) => unmodifiedType;

    public SigType GetFunctionPointerType(MethodSignature<SigType> signature) => new("fnptr", false, default);

    private static string Joined(string space, string name) => space.Length == 0 ? name : space + "." + name;
}
