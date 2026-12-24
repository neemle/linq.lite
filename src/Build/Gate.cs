using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace LinqLite.Build;

// The test every call site of a chain opens with: false as compiled, true once the whole chain is patched.
internal static class Gate
{
    public static string? Refusal(
        byte[] image,
        PEHeaders headers,
        MetadataReader reader,
        IReadOnlyList<MethodDefinitionHandle> gates,
        List<int> closed)
    {
        if (gates.Count != 1)
        {
            return "the chain has " + gates.Count + " gates";
        }

        var constants = MethodCode.Of(image, headers, reader.GetMethodDefinition(gates[0]))
            .Where(instruction => instruction.Code == OpCodes.Ldc_I4_0.Value
                || instruction.Code == OpCodes.Ldc_I4_1.Value)
            .ToList();
        if (constants.Count != 1)
        {
            return "the gate of the chain does not return one constant";
        }

        if (constants[0].Code == OpCodes.Ldc_I4_0.Value)
        {
            // A constant without an operand: its one byte lies before the place an operand would have.
            closed.Add(constants[0].Operand - 1);
        }

        return null;
    }

    public static bool Open(byte[] image, List<int> closed)
    {
        foreach (var at in closed)
        {
            image[at] = unchecked((byte)OpCodes.Ldc_I4_1.Value);
        }

        return closed.Count > 0;
    }
}
