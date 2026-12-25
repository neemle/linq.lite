using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection.Emit;

namespace Neemle.LinqLite.Tools;

internal sealed class OriginReader(TokenResolver resolver, OwnCode own)
{
    private static readonly string[] Numbers =
        ["ldc.", "ldlen", "conv.", "add", "sub", "mul", "div", "rem", "and", "or", "xor", "shl", "shr", "neg", "not",
        "ceq", "cgt", "clt", "ldind.i", "ldind.u", "ldind.r", "ldelem.i", "ldelem.u", "ldelem.r", "sizeof"];

    public Traced Read(FlowGraph graph, int index) => Read(graph, index, []);

    public static int? Local(IlInstruction instruction, string operation)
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

    private Traced Read(FlowGraph graph, int index, HashSet<int> open)
    {
        var instruction = graph.Code[index];
        var operation = instruction.Code;
        if (operation == OpCodes.Dup || operation == OpCodes.Castclass)
        {
            return Before(graph, index, open);
        }

        if (operation == OpCodes.Isinst)
        {
            var inner = Before(graph, index, open);
            return inner with { Kind = TracedKind.Reference, Tested = resolver.TypeOperand(instruction.Operand).Name };
        }

        if (operation == OpCodes.Box)
        {
            return Before(graph, index, open) with { Kind = TracedKind.Reference };
        }

        return Loaded(graph, index, open);
    }

    private Traced Loaded(FlowGraph graph, int index, HashSet<int> open)
    {
        var instruction = graph.Code[index];
        var operation = instruction.Code;
        if (operation == OpCodes.Ldfld || operation == OpCodes.Ldsfld)
        {
            var origin = operation == OpCodes.Ldfld ? GuardOrigin.InstanceField : GuardOrigin.StaticField;
            return Traced.From(resolver.Member(instruction.Operand).Value, origin);
        }

        if (operation == OpCodes.Call || operation == OpCodes.Callvirt)
        {
            return Called(graph, index);
        }

        if (Local(instruction, "ldarg") is { } argument)
        {
            return Argument(graph, index, argument);
        }

        return Local(instruction, "ldloc") is { } local ? Held(graph, index, local, open) : Other(instruction);
    }

    private Traced Other(IlInstruction instruction)
    {
        var operation = instruction.Code;
        if (operation == OpCodes.Ldnull)
        {
            return Traced.Null;
        }

        if (operation == OpCodes.Newobj)
        {
            return Traced.Of(TracedKind.Reference);
        }

        if (operation == OpCodes.Ldelem || operation == OpCodes.Ldobj || operation == OpCodes.Unbox_Any)
        {
            return Traced.From(resolver.TypeOperand(instruction.Operand), GuardOrigin.None);
        }

        return Numbers.Any(prefix => operation.Name!.StartsWith(prefix, StringComparison.Ordinal))
            ? Traced.Value
            : Traced.Unknown;
    }

    private Traced Before(FlowGraph graph, int index, HashSet<int> open) =>
        index > 0 && graph.BlockOf(index - 1) == graph.BlockOf(index)
            ? Read(graph, index - 1, open)
            : Traced.Unknown;

    private Traced Called(FlowGraph graph, int index)
    {
        var target = resolver.Member(graph.Code[index].Operand);
        if (target.Text == "System.Threading.Interlocked::Exchange")
        {
            return Before(graph, index, []).Kind == TracedKind.Null
                ? Traced.From(target.Value, GuardOrigin.Slot)
                : Traced.Unknown;
        }

        return Traced.From(target.Value, own.Has(target.TypeId) ? GuardOrigin.GeneratedCall : GuardOrigin.None);
    }

    private static Traced Argument(FlowGraph graph, int load, int argument)
    {
        var written = graph.Reaching(load, at => Local(graph.Code[at], "starg") == argument
            || Local(graph.Code[at], "ldarga") == argument);
        return written.Any(at => at >= 0)
            ? Traced.Unknown
            : Traced.From(graph.Method.Il.Arguments[argument], GuardOrigin.Argument);
    }

    private Traced Held(FlowGraph graph, int load, int local, HashSet<int> open)
    {
        var declared = Traced.From(graph.Method.Il.Locals[local], GuardOrigin.None);
        if (declared.Kind == TracedKind.Value)
        {
            return declared;
        }

        var written = graph.Reaching(load, at => Local(graph.Code[at], "stloc") == local
            || Local(graph.Code[at], "ldloca") == local).ToList();
        var values = new HashSet<Traced>();
        foreach (var at in written.Where(at => at < 0 || open.Add(at)))
        {
            values.Add(Written(graph, at, open));
            open.Remove(at);
        }

        return Merged(values);
    }

    private Traced Written(FlowGraph graph, int at, HashSet<int> open)
    {
        if (at < 0)
        {
            return Traced.Null;
        }

        return Local(graph.Code[at], "ldloca") is null ? Before(graph, at, open) : Traced.Unknown;
    }

    private static Traced Merged(HashSet<Traced> values)
    {
        var real = values.Where(value => value.Kind != TracedKind.Null).ToList();
        if (real.Count != 1)
        {
            return Traced.Unknown;
        }

        var tested = real[0].Tested.Length > 0;
        return real.Count == values.Count || tested ? real[0] : Traced.Unknown;
    }
}
