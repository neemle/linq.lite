using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;

namespace LinqLite.Build;

// Whether the call that consumes the delegate of a clause lambda can take the token of the generated method.
internal static class SiteCall
{
    // Null when the call is the one of the record; applied is set when it already names the generated method.
    public static string? Refusal(MetadataReader reader, SiteRecord record, int token, out bool applied)
    {
        var handle = MetadataTokens.EntityHandle(token);
        applied = handle == (EntityHandle)record.StandIn;
        var standIn = reader.GetMethodDefinition(record.StandIn);
        if (applied || StandInRefusal(reader, standIn) is not null)
        {
            return applied ? null : StandInRefusal(reader, standIn);
        }

        var arguments = ImmutableArray<string>.Empty;
        if (handle.Kind == HandleKind.MethodSpecification)
        {
            var specification = reader.GetMethodSpecification((MethodSpecificationHandle)handle);
            arguments = specification.DecodeSignature(TypeNames.Instance, ImmutableArray<string>.Empty);
            handle = specification.Method;
        }

        if (handle.Kind != HandleKind.MemberReference
            || !IsLink(reader, reader.GetMemberReference((MemberReferenceHandle)handle), record.Method))
        {
            return "the call after the clause lambda is not Enumerable." + record.Method;
        }

        var target = reader.GetMemberReference((MemberReferenceHandle)handle)
            .DecodeMethodSignature(TypeNames.Instance, arguments);
        var own = standIn.DecodeSignature(TypeNames.Instance, ImmutableArray<string>.Empty);
        return !target.Header.IsInstance && Same(TypeNames.Spelled(target), TypeNames.Spelled(own))
            ? null
            : "the signature of the call differs from the generated method";
    }

    private static bool Same(IEnumerable<string> first, IEnumerable<string> second) => first.SequenceEqual(second);

    private static string? StandInRefusal(MetadataReader reader, MethodDefinition standIn)
    {
        if ((standIn.Attributes & MethodAttributes.Static) == 0)
        {
            return "the generated method is not static";
        }

        return standIn.GetGenericParameters().Count == 0
            && reader.GetTypeDefinition(standIn.GetDeclaringType()).GetGenericParameters().Count == 0
            ? null
            : "the generated method is generic";
    }

    private static bool IsLink(MetadataReader reader, MemberReference member, string method)
    {
        if (reader.GetString(member.Name) != method || member.Parent.Kind != HandleKind.TypeReference)
        {
            return false;
        }

        var type = reader.GetTypeReference((TypeReferenceHandle)member.Parent);
        return reader.GetString(type.Name) == "Enumerable" && reader.GetString(type.Namespace) == "System.Linq";
    }
}
