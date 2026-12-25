using System;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal sealed partial class SubjectNames(IlImage image, OwnCode own)
{
    public const string ChainObject = "chain object";

    public const string CompilerClass = "compiler class";

    public const string OtherGenerated = "other generated type";

    private const string Attribute = "System.Runtime.CompilerServices.CompilerGeneratedAttribute";

    private const string Sequence = "System.Collections.Generic.IEnumerable`1";

    private readonly MetadataReader _metadata = image.Metadata;

    public string Type(string name, int type)
    {
        var element = name.IndexOf('[', StringComparison.Ordinal);
        var suffix = element < 0 ? string.Empty : name[element..];
        if (own.Has(type))
        {
            return Generated(type) + suffix;
        }

        return Parameter().Replace(name, "T");
    }

    private string Generated(int type)
    {
        var definition = _metadata.GetTypeDefinition(MetadataTokens.TypeDefinitionHandle(type));
        if (definition.GetCustomAttributes().Any(IsCompilerMade))
        {
            return CompilerClass;
        }

        return image.Types[type].Base != "System.ValueType" && IsSequence(definition) ? ChainObject : OtherGenerated;
    }

    private bool IsCompilerMade(CustomAttributeHandle handle)
    {
        var constructor = _metadata.GetCustomAttribute(handle).Constructor;
        return constructor.Kind == HandleKind.MemberReference
            && _metadata.GetMemberReference((MemberReferenceHandle)constructor).Parent is var parent
            && parent.Kind == HandleKind.TypeReference
            && SignatureNames.Full(_metadata, (TypeReferenceHandle)parent) == Attribute;
    }

    private bool IsSequence(TypeDefinition definition) => definition.GetInterfaceImplementations()
        .Select(handle => _metadata.GetInterfaceImplementation(handle).Interface)
        .Append(definition.BaseType)
        .Where(handle => !handle.IsNil)
        .Any(IsSequence);

    private bool IsSequence(EntityHandle handle)
    {
        if (handle.Kind == HandleKind.TypeSpecification)
        {
            var specification = _metadata.GetTypeSpecification((TypeSpecificationHandle)handle);
            handle = specification.DecodeSignature(SignatureNames.Instance, []).Definition;
        }

        return handle.Kind switch
        {
            HandleKind.TypeReference =>
                SignatureNames.Full(_metadata, (TypeReferenceHandle)handle) == Sequence,
            HandleKind.TypeDefinition =>
                IsSequence(_metadata.GetTypeDefinition((TypeDefinitionHandle)handle)),
            _ => false,
        };
    }

    [GeneratedRegex("!!?[0-9]+")]
    private static partial Regex Parameter();
}
