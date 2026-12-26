using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection.Metadata;

namespace LinqLite.Build;

// Spells the types of a signature of this module, with the type arguments of a call put in, so two can be compared.
internal sealed class TypeNames : ISignatureTypeProvider<string, ImmutableArray<string>>
{
    public static readonly TypeNames Instance = new();

    public string GetPrimitiveType(PrimitiveTypeCode typeCode) => typeCode.ToString();

    public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind)
    {
        var type = reader.GetTypeDefinition(handle);
        var name = reader.GetString(type.Name);
        var outer = type.GetDeclaringType();
        return outer.IsNil
            ? reader.GetString(type.Namespace) + "." + name
            : GetTypeFromDefinition(reader, outer, rawTypeKind) + "+" + name;
    }

    public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
    {
        var type = reader.GetTypeReference(handle);
        var name = reader.GetString(type.Name);
        var scope = type.ResolutionScope;
        if (scope.Kind == HandleKind.TypeReference)
        {
            return GetTypeFromReference(reader, (TypeReferenceHandle)scope, rawTypeKind) + "+" + name;
        }

        var assembly = scope.Kind == HandleKind.AssemblyReference
            ? reader.GetString(reader.GetAssemblyReference((AssemblyReferenceHandle)scope).Name)
            : string.Empty;
        return "[" + assembly + "]" + reader.GetString(type.Namespace) + "." + name;
    }

    public string GetTypeFromSpecification(
        MetadataReader reader,
        ImmutableArray<string> genericContext,
        TypeSpecificationHandle handle,
        byte rawTypeKind) =>
        reader.GetTypeSpecification(handle).DecodeSignature(this, genericContext);

    public string GetSZArrayType(string elementType) => elementType + "[]";

    public string GetArrayType(string elementType, ArrayShape shape) =>
        elementType + "[" + shape.Rank + ";" + string.Join(",", shape.Sizes) + ";"
        + string.Join(",", shape.LowerBounds) + "]";

    public string GetByReferenceType(string elementType) => elementType + "&";

    public string GetPointerType(string elementType) => elementType + "*";

    public string GetPinnedType(string elementType) => elementType + " pinned";

    public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments) =>
        genericType + "<" + string.Join(",", typeArguments) + ">";

    public string GetGenericTypeParameter(ImmutableArray<string> genericContext, int index) => "!" + index;

    public string GetGenericMethodParameter(ImmutableArray<string> genericContext, int index) =>
        index < genericContext.Length ? genericContext[index] : "!!" + index;

    public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired) =>
        unmodifiedType + (isRequired ? " modreq " : " modopt ") + modifier;

    public string GetFunctionPointerType(MethodSignature<string> signature) =>
        "fnptr " + signature.Header.RawValue + " " + string.Join(",", Spelled(signature));

    public static IEnumerable<string> Spelled(MethodSignature<string> signature) =>
        new[] { signature.ReturnType }.Concat(signature.ParameterTypes);
}
