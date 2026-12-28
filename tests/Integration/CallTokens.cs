// The calls of one compiled method, named; the walk over the body is the one of the patch step.
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using LinqLite.Build;

namespace LinqLite.Integration.Tests;

internal static class CallTokens
{
    public static IReadOnlyList<(string Name, bool Framework, int Token, int Offset)> Of(
        byte[] image,
        string type,
        string method)
    {
        using var file = new PEReader(new MemoryStream(image));
        var reader = file.GetMetadataReader();
        var definition = reader.MethodDefinitions.Select(reader.GetMethodDefinition).Single(candidate =>
            reader.GetString(candidate.Name) == method
            && reader.GetString(reader.GetTypeDefinition(candidate.GetDeclaringType()).Name) == type);
        return Calls(image, file.PEHeaders, reader, definition);
    }

    // Every call of every body of the module.
    public static IReadOnlyList<(string Name, bool Framework, int Token, int Offset)> All(byte[] image)
    {
        using var file = new PEReader(new MemoryStream(image));
        var reader = file.GetMetadataReader();
        return [.. reader.MethodDefinitions.Select(reader.GetMethodDefinition)
            .SelectMany(method => Calls(image, file.PEHeaders, reader, method))];
    }

    private static List<(string Name, bool Framework, int Token, int Offset)> Calls(
        byte[] image,
        PEHeaders headers,
        MetadataReader reader,
        MethodDefinition method) =>
        [.. MethodCode.Of(image, headers, method)
            .Where(instruction => instruction.Code == OpCodes.Call.Value)
            .Select(instruction => Named(reader, MethodCode.Int32(image, instruction.Operand), instruction.Operand))];

    private static (string Name, bool Framework, int Token, int Offset) Named(MetadataReader reader, int token, int at)
    {
        var handle = MetadataTokens.EntityHandle(token);
        if (handle.Kind == HandleKind.MethodSpecification)
        {
            handle = reader.GetMethodSpecification((MethodSpecificationHandle)handle).Method;
        }

        if (handle.Kind == HandleKind.MethodDefinition)
        {
            var own = reader.GetMethodDefinition((MethodDefinitionHandle)handle);
            return (reader.GetString(own.Name), false, token, at);
        }

        var member = reader.GetMemberReference((MemberReferenceHandle)handle);
        var framework = member.Parent.Kind == HandleKind.TypeReference
            && reader.GetString(reader.GetTypeReference((TypeReferenceHandle)member.Parent).Name) == "Enumerable";
        return (reader.GetString(member.Name), framework, token, at);
    }
}
