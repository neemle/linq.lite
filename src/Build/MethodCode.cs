using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace LinqLite.Build;

// Walks the body of one method where it lies in the image, so that an operand can be read and written in place.
internal static class MethodCode
{
    private const byte Prefix = 0xFE;

    private const int TinyFormat = 2;

    private static readonly Dictionary<short, OpCode> Codes = typeof(OpCodes).GetFields()
        .Select(field => field.GetValue(null)).OfType<OpCode>()
        .ToDictionary(code => code.Value);

    public static IEnumerable<Instruction> Of(byte[] image, PEHeaders headers, MethodDefinition method)
    {
        if (method.RelativeVirtualAddress == 0)
        {
            yield break;
        }

        var (at, end) = Body(image, headers, method.RelativeVirtualAddress);
        while (at < end)
        {
            var wide = image[at] == Prefix;
            var code = Codes[unchecked((short)(wide ? (Prefix << 8) | image[at + 1] : image[at]))];
            at += wide ? 2 : 1;
            yield return new Instruction(code.Value, at);
            at += Size(code.OperandType, image, at);
        }
    }

    public static int Int32(byte[] image, int at) =>
        image[at] | (image[at + 1] << 8) | (image[at + 2] << 16) | (image[at + 3] << 24);

    private static (int Start, int End) Body(byte[] image, PEHeaders headers, int address)
    {
        var section = headers.SectionHeaders[headers.GetContainingSectionIndex(address)];
        var header = section.PointerToRawData + address - section.VirtualAddress;
        if ((image[header] & 3) == TinyFormat)
        {
            return (header + 1, header + 1 + (image[header] >> 2));
        }

        var start = header + ((image[header + 1] >> 4) * 4);
        return (start, start + Int32(image, header + 4));
    }

    private static int Size(OperandType operand, byte[] image, int at) => operand switch
    {
        OperandType.InlineNone => 0,
        OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
        OperandType.InlineVar => 2,
        OperandType.InlineI8 or OperandType.InlineR => 8,
        OperandType.InlineSwitch => 4 + (4 * Int32(image, at)),
        _ => 4,
    };
}
