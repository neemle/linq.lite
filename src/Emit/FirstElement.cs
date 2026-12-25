using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The first element has a loop of its own, so no later loop asks whether there was one; a mark holds the loops.
internal static class FirstElement
{
    private static readonly ConditionalWeakTable<CsStatement, Marked> Marks = new();

    public static TerminalParts Taken(ChainShape shape, TerminalParts parts) =>
        parts.Phases.Count > 0 && Applies(shape)
            ? parts with { Element = current => [Mark(current, parts.Phases)] }
            : parts;

    public static CsStatement[]? Loops(
        CsExpression more,
        IReadOnlyList<CsStatement> body,
        Func<List<CsStatement>, IEnumerable<CsStatement>> read)
    {
        if (body.Count == 0 || !Marks.TryGetValue(body[^1], out var mark))
        {
            return null;
        }

        var stages = body.Take(body.Count - 1).ToList();
        CsStatement Loop(ElementPhase phase)
        {
            var walked = Cs.While(more, Cs.Body([.. read([.. stages, .. phase.Element(mark.Current)])]));
            return phase.When is { } when ? Cs.If(when, Cs.Body(walked)) : walked;
        }

        return [.. mark.Phases.Select(Loop)];
    }

    // Only a walk that is one loop by index or by enumerator over Where and Select; any other keeps its test.
    private static bool Applies(ChainShape shape) =>
        shape is { Compact: false, Stepped: false, AsksParts: false, IsStaged: false, Opened: false }
        && shape is { Segmented: false, Upstream: null, WalksWindow: false, Fed: null }
        && shape.Rings.Count == 0 && !ChunkForm.Drives(shape) && !shape.SkipTakeGroups.Any()
        && Enumerable.Range(0, shape.Stages).All(stage => Plain(shape, stage))
        && OneLoop(shape);

    private static bool OneLoop(ChainShape shape) => shape.Plan.Collection is { } root
        ? root.Walk is CollectionWalk.Index or CollectionWalk.OwnList or CollectionWalk.Enumerator
            or CollectionWalk.Interface
        : shape.Plan.Root is RootKind.Array or RootKind.List;

    private static bool Plain(ChainShape shape, int stage)
    {
        var op = shape.Plan.Stages[stage].Operator;
        return shape.IsDelegate(stage) && (OperatorTraits.Filters(op) || OperatorTraits.Maps(op));
    }

    private static CsStatement Mark(string current, IReadOnlyList<ElementPhase> phases)
    {
        var mark = Cs.Statement(Cs.Id("phases"));
        Marks.Add(mark, new Marked(current, phases));
        return mark;
    }

    private sealed class Marked(string current, IReadOnlyList<ElementPhase> phases)
    {
        public string Current { get; } = current;

        public IReadOnlyList<ElementPhase> Phases { get; } = phases;
    }
}
