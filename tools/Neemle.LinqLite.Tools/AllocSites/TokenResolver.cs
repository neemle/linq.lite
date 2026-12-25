using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;

namespace Neemle.LinqLite.Tools;

internal sealed class TokenResolver(IlImage image)
{
    private readonly MetadataReader _metadata = image.Metadata;

    private readonly Dictionary<int, MemberTarget> _members = [];

    public MemberTarget Member(int token)
    {
        if (!_members.TryGetValue(token, out var target))
        {
            target = Resolve(MetadataTokens.EntityHandle(token));
            _members.Add(token, target);
        }

        return target;
    }

    public SigType TypeOperand(int token) => Type(MetadataTokens.EntityHandle(token));

    public SigType Type(EntityHandle handle)
    {
        var type = TypeOf(handle, []);
        return type with { Name = Declaring(type) };
    }

    public string Signature(int method, ImmutableArray<string> context)
    {
        var definition = _metadata.GetMethodDefinition(MetadataTokens.MethodDefinitionHandle(method));
        return Text(definition.DecodeSignature(SignatureNames.Instance, context));
    }

    private static string Text(MethodSignature<SigType> signature) =>
        signature.ReturnType.Name + "(" + string.Join(",", signature.ParameterTypes.Select(t => t.Name)) + ")`"
        + signature.GenericParameterCount;

    private SigType TypeOf(EntityHandle handle, ImmutableArray<string> context) => handle.Kind switch
    {
        HandleKind.TypeDefinition =>
            SignatureNames.Instance.GetTypeFromDefinition(_metadata, (TypeDefinitionHandle)handle, 0),
        HandleKind.TypeReference =>
            SignatureNames.Instance.GetTypeFromReference(_metadata, (TypeReferenceHandle)handle, 0),
        _ => _metadata.GetTypeSpecification((TypeSpecificationHandle)handle)
            .DecodeSignature(SignatureNames.Instance, context),
    };

    private MemberTarget Resolve(EntityHandle handle) => handle.Kind switch
    {
        HandleKind.MethodDefinition => Defined((MethodDefinitionHandle)handle),
        HandleKind.FieldDefinition => Field((FieldDefinitionHandle)handle),
        HandleKind.MethodSpecification => Instantiated((MethodSpecificationHandle)handle),
        HandleKind.MemberReference => Referenced((MemberReferenceHandle)handle),
        _ => new MemberTarget(Type(handle).Name, string.Empty, -1, -1, default),
    };

    private MemberTarget Defined(MethodDefinitionHandle handle)
    {
        var method = _metadata.GetMethodDefinition(handle);
        var owner = method.GetDeclaringType();
        return new MemberTarget(
            SignatureNames.Full(_metadata, owner),
            _metadata.GetString(method.Name),
            IlImage.Id(owner),
            IlImage.Id(handle),
            method.DecodeSignature(SignatureNames.Instance, []).ReturnType);
    }

    private MemberTarget Field(FieldDefinitionHandle handle)
    {
        var field = _metadata.GetFieldDefinition(handle);
        var owner = field.GetDeclaringType();
        return new MemberTarget(
            SignatureNames.Full(_metadata, owner),
            _metadata.GetString(field.Name),
            IlImage.Id(owner),
            -1,
            field.DecodeSignature(SignatureNames.Instance, []));
    }

    private MemberTarget Instantiated(MethodSpecificationHandle handle)
    {
        var specification = _metadata.GetMethodSpecification(handle);
        var inner = Resolve(specification.Method);
        if (inner.Value.Name is not { } name || !name.StartsWith("!!", StringComparison.Ordinal)
            || !int.TryParse(name.AsSpan(2), NumberStyles.None, CultureInfo.InvariantCulture, out var index))
        {
            return inner;
        }

        var arguments = specification.DecodeSignature(SignatureNames.Instance, []);
        return inner with { Value = arguments[index] };
    }

    private MemberTarget Referenced(MemberReferenceHandle handle)
    {
        var reference = _metadata.GetMemberReference(handle);
        var parent = TypeOf(reference.Parent, []);
        var name = _metadata.GetString(reference.Name);
        var owner = Owner(parent);
        var declaring = Declaring(parent);
        if (reference.GetKind() == MemberReferenceKind.Field)
        {
            var type = reference.DecodeFieldSignature(SignatureNames.Instance, []);
            return new MemberTarget(declaring, name, owner, -1, type);
        }

        var signature = reference.DecodeMethodSignature(SignatureNames.Instance, []);
        var method = owner < 0 ? -1 : Find(owner, name, Text(signature));
        return new MemberTarget(declaring, name, owner, method, Closed(reference.Parent, signature.ReturnType));
    }

    private SigType Closed(EntityHandle parent, SigType value)
    {
        if (parent.Kind != HandleKind.TypeSpecification || !value.Name.StartsWith('!')
            || !int.TryParse(value.Name.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out var index))
        {
            return value;
        }

        var specification = _metadata.GetTypeSpecification((TypeSpecificationHandle)parent);
        var blob = _metadata.GetBlobReader(specification.Signature);
        if (blob.ReadSignatureTypeCode() != SignatureTypeCode.GenericTypeInstance)
        {
            return value;
        }

        blob.ReadByte();
        blob.ReadTypeHandle();
        var decoder = new SignatureDecoder<SigType, ImmutableArray<string>>(SignatureNames.Instance, _metadata, []);
        var arguments = Enumerable.Range(0, blob.ReadCompressedInteger())
            .Select(_ => decoder.DecodeType(ref blob))
            .ToList();
        return index < arguments.Count ? arguments[index] : value;
    }

    public static int Owner(SigType type) =>
        !type.Definition.IsNil && type.Definition.Kind == HandleKind.TypeDefinition
            ? IlImage.Id(type.Definition)
            : -1;

    private string Declaring(SigType type)
    {
        if (type.Definition.IsNil || type.Name.EndsWith(']'))
        {
            return type.Name;
        }

        return type.Definition.Kind == HandleKind.TypeDefinition
            ? SignatureNames.Full(_metadata, (TypeDefinitionHandle)type.Definition)
            : SignatureNames.Full(_metadata, (TypeReferenceHandle)type.Definition);
    }

    private int Find(int owner, string name, string signature) => image.Types[owner].Methods
        .Where(method => image.Methods[method].Name == name && Signature(method, []) == signature)
        .DefaultIfEmpty(-1)
        .First();
}
