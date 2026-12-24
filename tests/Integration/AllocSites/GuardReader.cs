using System.Collections.Immutable;
using System.Globalization;
using System.Reflection.Emit;

namespace LinqLite.Integration;

public sealed class GuardReader(TokenResolver resolver, OwnCode own)
{
    private static readonly OpCode[] PassesThrough = [OpCodes.Dup, OpCodes.Isinst, OpCodes.Castclass];

    private static readonly Dictionary<OpCode, GuardSource> Fields = new()
    {
        [OpCodes.Ldfld] = GuardSource.InstanceField,
        [OpCodes.Ldsfld] = GuardSource.StaticField,
    };

    public Guard Of(FlowGraph graph, int block)
    {
        if (graph.InHandler(block))
        {
            return Guard.Handler;
        }

        return graph.Controller(block) is { } controller
            ? Branch(graph, graph.LastOf(controller.Block), controller.Jumped)
            : Guard.Unconditional;
    }

    private Guard Branch(FlowGraph graph, int last, bool jumped)
    {
        if (Test(graph.Code, last) is not { } test
            || !Straight(graph, test.Value, last)
            || Source(graph, test.Value, []) is not { } source)
        {
            return Guard.Unrecognised;
        }

        return new Guard(GuardKind.NullTest, source.Source, source.Generated, jumped == test.JumpsWhenNull);
    }

    private static (int Value, bool JumpsWhenNull)? Test(ImmutableArray<IlInstruction> code, int last)
    {
        var name = code[last].Code.Name!;
        var previous = last > 0 ? code[last - 1].Code : OpCodes.Nop;
        var compared = last > 1 && code[last - 2].Code == OpCodes.Ldnull;
        if (name.StartsWith("brtrue", StringComparison.Ordinal) || name.StartsWith("brfalse", StringComparison.Ordinal))
        {
            var falls = name.StartsWith("brfalse", StringComparison.Ordinal);
            return compared && (previous == OpCodes.Ceq || previous == OpCodes.Cgt_Un)
                ? (last - 3, falls == (previous == OpCodes.Cgt_Un))
                : (last - 1, falls);
        }

        var equality = name.StartsWith("beq", StringComparison.Ordinal);
        return previous == OpCodes.Ldnull && (equality || name.StartsWith("bne", StringComparison.Ordinal))
            ? (last - 2, equality)
            : null;
    }

    private static bool Straight(FlowGraph graph, int producer, int consumer) =>
        producer >= 0 && graph.BlockOf(producer) == graph.BlockOf(consumer);

    private (GuardSource Source, bool Generated)? Source(FlowGraph graph, int index, HashSet<int> open)
    {
        var instruction = graph.Code[index];
        var operation = instruction.Code;
        if (PassesThrough.Contains(operation))
        {
            return Straight(graph, index - 1, index) ? Source(graph, index - 1, open) : null;
        }

        if (Fields.TryGetValue(operation, out var field))
        {
            return Valued(field, resolver.Member(instruction.Operand).Value);
        }

        if (operation == OpCodes.Call || operation == OpCodes.Callvirt)
        {
            return Called(graph, index);
        }

        return Local(instruction, "ldloc") is { } local ? Stored(graph, index, local, open) : null;
    }

    private (GuardSource Source, bool Generated)? Valued(GuardSource source, SigType value) =>
        value.IsReference ? (source, own.Declares(value)) : null;

    private (GuardSource Source, bool Generated)? Called(FlowGraph graph, int index)
    {
        var target = resolver.Member(graph.Code[index].Operand);
        if (target.Text == "System.Threading.Interlocked::Exchange")
        {
            return Straight(graph, index - 1, index) && graph.Code[index - 1].Code == OpCodes.Ldnull
                ? (GuardSource.Slot, own.Declares(target.Value))
                : null;
        }

        return own.Has(target.TypeId) ? Valued(GuardSource.GeneratedCall, target.Value) : null;
    }

    private (GuardSource Source, bool Generated)? Stored(FlowGraph graph, int load, int local, HashSet<int> open)
    {
        var sources = new HashSet<(GuardSource, bool)?>();
        var stores = graph.Reaching(load, index => Local(graph.Code[index], "stloc") == local).ToList();
        foreach (var store in stores.Where(store => graph.Code[store - 1].Code != OpCodes.Ldnull
            || !Straight(graph, store - 1, store)))
        {
            if (open.Add(store))
            {
                sources.Add(Straight(graph, store - 1, store) ? Source(graph, store - 1, open) : null);
                open.Remove(store);
            }
        }

        return sources.Count == 1 ? sources.Single() : null;
    }

    private static int? Local(IlInstruction instruction, string operation)
    {
        var name = instruction.Code.Name!;
        if (name == operation || name == operation + ".s")
        {
            return instruction.Operand;
        }

        return name.StartsWith(operation + ".", StringComparison.Ordinal)
            ? int.Parse(name.AsSpan(operation.Length + 1), CultureInfo.InvariantCulture)
            : null;
    }
}
