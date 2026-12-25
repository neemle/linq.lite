using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;

namespace Neemle.LinqLite.Tools;

internal static class IlReader
{
    private const int Prefixed = 0xFE;

    private static readonly Dictionary<short, OpCode> Codes = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(field => (OpCode)field.GetValue(null)!)
        .ToDictionary(code => code.Value);

    public static ImmutableArray<IlInstruction> Read(BlobReader body)
    {
        var instructions = ImmutableArray.CreateBuilder<IlInstruction>();
        while (body.RemainingBytes > 0)
        {
            instructions.Add(Next(ref body));
        }

        return instructions.ToImmutable();
    }

    private static IlInstruction Next(ref BlobReader body)
    {
        var offset = body.Offset;
        int value = body.ReadByte();
        if (value == Prefixed)
        {
            value = (Prefixed << 8) | body.ReadByte();
        }

        var code = Codes[unchecked((short)value)];
        return code.OperandType switch
        {
            OperandType.ShortInlineBrTarget => Jump(offset, code, body.ReadSByte(), body.Offset),
            OperandType.InlineBrTarget => Jump(offset, code, body.ReadInt32(), body.Offset),
            OperandType.InlineSwitch => Switch(offset, code, ref body),
            _ => new IlInstruction(offset, code, Operand(code.OperandType, ref body), []),
        };
    }

    private static IlInstruction Jump(int offset, OpCode code, int delta, int next) =>
        new(offset, code, 0, [next + delta]);

    private static IlInstruction Switch(int offset, OpCode code, ref BlobReader body)
    {
        var deltas = new int[body.ReadInt32()];
        for (var index = 0; index < deltas.Length; index++)
        {
            deltas[index] = body.ReadInt32();
        }

        var next = body.Offset;
        return new IlInstruction(offset, code, 0, [.. deltas.Select(delta => next + delta)]);
    }

    private static int Operand(OperandType type, ref BlobReader body)
    {
        switch (type)
        {
            case OperandType.InlineNone:
                return 0;
            case OperandType.ShortInlineI:
            case OperandType.ShortInlineVar:
                return body.ReadByte();
            case OperandType.InlineVar:
                return body.ReadUInt16();
            case OperandType.InlineI8:
            case OperandType.InlineR:
                body.Offset += 8;
                return 0;
            default:
                return body.ReadInt32();
        }
    }
}
