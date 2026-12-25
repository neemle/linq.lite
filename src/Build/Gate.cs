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
        ILookup<int, MethodDefinitionHandle> bodies,
        List<int> closed)
    {
        if (gates.Count != 1)
        {
            return "the chain has " + gates.Count + " gates";
        }

        // A build that is not deterministic stores identical small methods as one body: a write would change them all.
        var gate = reader.GetMethodDefinition(gates[0]);
        if (bodies[gate.RelativeVirtualAddress].Skip(1).Any())
        {
            return "the gate of the chain shares its body with another method";
        }

        var constants = MethodCode.Of(image, headers, gate)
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
