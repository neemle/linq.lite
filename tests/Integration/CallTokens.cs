// The calls of one compiled method and the place of their tokens in the image, for the spike of LINQ-414.
using System.Buffers.Binary;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace LinqLite.Integration.Tests;

internal static class CallTokens
{
    private const int TwoByte = 0xFE;

    private static readonly Dictionary<int, OpCode> Codes = typeof(OpCodes).GetFields()
        .Select(field => field.GetValue(null)).OfType<OpCode>()
        .ToDictionary(code => (int)(ushort)code.Value);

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
        var section = file.PEHeaders.SectionHeaders[
            file.PEHeaders.GetContainingSectionIndex(definition.RelativeVirtualAddress)];
        var start = section.PointerToRawData + definition.RelativeVirtualAddress - section.VirtualAddress;
        start += (image[start] & 3) == 2 ? 1 : 12;
        var code = file.GetMethodBody(definition.RelativeVirtualAddress).GetILBytes()!;
        return
        [
            .. Operands(code).Select(at =>
                Named(reader, BinaryPrimitives.ReadInt32LittleEndian(code.AsSpan(at)), start + at)),
        ];
    }

    public static byte[] Replaced(byte[] image, IEnumerable<(int Offset, int Token)> changes)
    {
        var copy = image.ToArray();
        foreach (var (offset, token) in changes)
        {
            BinaryPrimitives.WriteInt32LittleEndian(copy.AsSpan(offset), token);
        }

        return copy;
    }

    private static IEnumerable<int> Operands(byte[] code)
    {
        for (var at = 0; at < code.Length;)
        {
            var wide = code[at] == TwoByte;
            var one = Codes[wide ? (TwoByte << 8) | code[at + 1] : code[at]];
            at += wide ? 2 : 1;
            if (one == OpCodes.Call)
            {
                yield return at;
            }

            at += Size(one.OperandType, code, at);
        }
    }

    private static int Size(OperandType operand, byte[] code, int at) => operand switch
    {
        OperandType.InlineNone => 0,
        OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
        OperandType.InlineVar => 2,
        OperandType.InlineI8 or OperandType.InlineR => 8,
        OperandType.InlineSwitch => 4 + (4 * BinaryPrimitives.ReadInt32LittleEndian(code.AsSpan(at))),
        _ => 4,
    };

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
