using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace LinqLite.Build;

// Where the module takes the address of each clause lambda, and the first call behind it in the same body.
internal static class Delegates
{
    private const int GenericInstance = 0x15;

    public static Dictionary<MethodDefinitionHandle, List<int>> CallsAfter(
        byte[] image,
        PEHeaders headers,
        MetadataReader reader,
        IEnumerable<MethodDefinitionHandle> lambdas)
    {
        var found = lambdas.Distinct().ToDictionary(lambda => lambda, _ => new List<int>());
        foreach (var method in reader.MethodDefinitions)
        {
            Body(image, reader, MethodCode.Of(image, headers, reader.GetMethodDefinition(method)), found);
        }

        return found;
    }

    private static void Body(
        byte[] image,
        MetadataReader reader,
        IEnumerable<Instruction> instructions,
        Dictionary<MethodDefinitionHandle, List<int>> found)
    {
        var open = new List<(List<int> Calls, int Index)>();
        foreach (var instruction in instructions)
        {
            if (instruction.Code == OpCodes.Ldftn.Value
                && Named(reader, MethodCode.Int32(image, instruction.Operand)) is var lambda
                && found.TryGetValue(lambda, out var calls))
            {
                calls.Add(-1);
                open.Add((calls, calls.Count - 1));
            }
            else if (instruction.Code == OpCodes.Call.Value)
            {
                foreach (var (waiting, index) in open)
                {
                    waiting[index] = instruction.Operand;
                }

                open.Clear();
            }
        }
    }

    // A lambda of a generic type is named by a member of its constructed type.
    private static MethodDefinitionHandle Named(MetadataReader reader, int token)
    {
        var handle = MetadataTokens.EntityHandle(token);
        if (handle.Kind == HandleKind.MethodDefinition)
        {
            return (MethodDefinitionHandle)handle;
        }

        if (handle.Kind != HandleKind.MemberReference)
        {
            return default;
        }

        var member = reader.GetMemberReference((MemberReferenceHandle)handle);
        var type = Constructed(reader, member.Parent);
        if (type.IsNil)
        {
            return default;
        }

        var name = reader.GetString(member.Name);
        return reader.GetTypeDefinition(type).GetMethods()
            .FirstOrDefault(method => reader.GetString(reader.GetMethodDefinition(method).Name) == name);
    }

    private static TypeDefinitionHandle Constructed(MetadataReader reader, EntityHandle parent)
    {
        if (parent.Kind != HandleKind.TypeSpecification)
        {
            return default;
        }

        var specification = reader.GetTypeSpecification((TypeSpecificationHandle)parent);
        var blob = reader.GetBlobReader(specification.Signature);
        if (blob.ReadByte() != GenericInstance)
        {
            return default;
        }

        blob.ReadByte();
        var type = blob.ReadTypeHandle();
        return type.Kind == HandleKind.TypeDefinition ? (TypeDefinitionHandle)type : default;
    }
}
