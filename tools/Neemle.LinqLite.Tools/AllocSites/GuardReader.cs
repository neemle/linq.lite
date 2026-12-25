using System;
using System.Reflection.Emit;
using Compared = (int Value, bool JumpsWhenNull, bool AgainstNull);

namespace Neemle.LinqLite.Tools;

internal sealed class GuardReader(TokenResolver resolver, OwnCode own)
{
    private readonly OriginReader _origins = new(resolver, own);

    public Guard Of(FlowGraph graph, int block)
    {
        if (graph.InHandler(block))
        {
            return Guard.Handler;
        }

        if (graph.Guarding(block) is { } edge)
        {
            return Branch(graph, graph.LastOf(edge.Block), edge.Jumped);
        }

        return graph.Conditional(block) ? Guard.Unrecognised : Guard.Unconditional;
    }

    private Guard Branch(FlowGraph graph, int last, bool jumped)
    {
        var test = Test(graph, last);
        if (test.Value < 0 || graph.BlockOf(test.Value) != graph.BlockOf(last))
        {
            return Guard.Unrecognised;
        }

        var read = _origins.Read(graph, test.Value);
        if (read.Kind == TracedKind.Value && !test.AgainstNull)
        {
            return Guard.Value;
        }

        var zero = graph.Code[last].Code.Name!.StartsWith("br", StringComparison.Ordinal) || test.AgainstNull;
        if (read.Kind != TracedKind.Reference || read.Origin == GuardOrigin.None || !zero)
        {
            return Guard.Unrecognised;
        }

        var absent = jumped == test.JumpsWhenNull;
        return read.Tested.Length == 0
            ? Guard.Null(read.Origin, absent)
            : Guard.TypeOf(read.Origin, absent, read.Tested);
    }

    private static Compared Test(FlowGraph graph, int last)
    {
        var name = graph.Code[last].Code.Name!;
        if (name.StartsWith("brtrue", StringComparison.Ordinal) || name.StartsWith("brfalse", StringComparison.Ordinal))
        {
            return Single(graph, last, name.StartsWith("brfalse", StringComparison.Ordinal));
        }

        var equality = name.StartsWith("beq", StringComparison.Ordinal);
        var comparesNull = (equality || name.StartsWith("bne", StringComparison.Ordinal))
            && last > 1 && graph.Code[last - 1].Code == OpCodes.Ldnull;
        return comparesNull ? (last - 2, equality, true) : (last - 1, false, false);
    }

    private static Compared Single(FlowGraph graph, int last, bool falls)
    {
        if (last < 3 || graph.Code[last - 2].Code != OpCodes.Ldnull)
        {
            return (last - 1, falls, false);
        }

        var compare = graph.Code[last - 1].Code;
        return compare == OpCodes.Ceq || compare == OpCodes.Cgt_Un
            ? (last - 3, falls == (compare == OpCodes.Cgt_Un), true)
            : (last - 1, falls, false);
    }
}
