// Part of the statement language of docs/design-stage-composition.md, 3.3.
using System.Collections.Immutable;

namespace Neemle.LinqLite.Core.Code;

/// <summary>
/// Folds a producer with a consumer into the statements of a helper body: the counters of Skip and Take, the loop over the leaf with the guard of the Take counters, the per-item steps in chain order with typed edges, the consumer at the end of
/// the chain, and what the consumer does after the last item. The edges are Next (a dropped item); the labels and jumps come from the emitter.
/// </summary>
public static class ProducerFold
{
    private static readonly TypeRef IntType = new("int");
    private static readonly TypeRef BoolType = new("bool");

    public static Folded Fold(ProgramBuilder builder, Producer producer, Consumer consumer)
    {
        var (source, steps) = Flatten(producer);
        var state = new FoldState(builder, source.Element, builder.NewLocal("item", source.Element));
        foreach (var step in steps) ApplyStep(state, step);
        var after = ApplyConsumer(state, consumer);
        var loop = new EnumerateLoop(builder.NewLevel(), state.Item, source.Source, source.Kind, state.Guard, [.. state.Body]);
        return new Folded([.. state.Before, loop, .. after.Statements], after.Returns);
    }

    private static (Enumerate Source, List<PipeStep> Steps) Flatten(Producer producer)
    {
        var steps = new List<PipeStep>();
        var leaf = producer;
        while (leaf is Pipe pipe)
        {
            steps.Insert(0, pipe.Step);
            leaf = pipe.Source;
        }
        if (leaf is not Enumerate source) throw new ArgumentException("a producer ends in a leaf", nameof(producer));
        return (source, steps);
    }

    private static void ApplyStep(FoldState state, PipeStep step)
    {
        switch (step)
        {
            case Filter filter:
                state.Body.Add(new If(new Unary(UnaryOp.Not, new CallSlot(filter.Slot, [state.Current])), [state.Builder.NewEdge(EdgeKind.Next)], []));
                break;
            case Map map:
                var mapped = state.Builder.NewLocal("mapped", map.Output);
                state.Body.Add(state.Builder.DeclareLocal(mapped, new CallSlot(map.Slot, [state.Current])));
                state.Current = new LocalRef(mapped);
                state.CurrentType = map.Output;
                break;
            case SkipCount skip:
                ApplySkip(state, skip);
                break;
            case TakeCount take:
                ApplyTake(state, take);
                break;
            default:
                throw new ArgumentException("unknown step of a producer", nameof(step));
        }
    }

    private static void ApplySkip(FoldState state, SkipCount skip)
    {
        var toSkip = state.Builder.NewLocal("skip", IntType);
        state.Before.Add(state.Builder.DeclareLocal(toSkip, skip.Count));
        var decrement = new Assign(toSkip, new Binary(BinaryOp.Subtract, new LocalRef(toSkip), new IntConst(1)));
        state.Body.Add(new If(new Binary(BinaryOp.Greater, new LocalRef(toSkip), new IntConst(0)), [decrement, state.Builder.NewEdge(EdgeKind.Next)], []));
    }

    private static void ApplyTake(FoldState state, TakeCount take)
    {
        var remaining = state.Builder.NewLocal("remaining", IntType);
        state.Before.Add(state.Builder.DeclareLocal(remaining, take.Count));
        state.Body.Add(new Assign(remaining, new Binary(BinaryOp.Subtract, new LocalRef(remaining), new IntConst(1))));
        var open = new Binary(BinaryOp.Greater, new LocalRef(remaining), new IntConst(0));
        state.Guard = state.Guard == null ? open : new Binary(BinaryOp.And, state.Guard, open);
    }

    private static (List<Stmt> Statements, TypeRef Returns) ApplyConsumer(FoldState state, Consumer consumer)
    {
        switch (consumer)
        {
            case ConsumeCount:
                var count = state.Builder.NewLocal("count", IntType);
                state.Before.Add(state.Builder.DeclareLocal(count, new IntConst(0)));
                state.Body.Add(new Assign(count, new Binary(BinaryOp.Add, new LocalRef(count), new IntConst(1), Checked: true)));
                return ([new Return(new LocalRef(count))], IntType);
            case ConsumeAny:
                state.Body.Add(new Return(new BoolConst(true)));
                return ([new Return(new BoolConst(false))], BoolType);
            case ConsumeFirst first:
                state.Body.Add(new Return(state.Current));
                Stmt end = first.OrDefault ? new Return(new DefaultOf(state.CurrentType)) : new Throw(ThrowKind.NoElements, null);
                return ([end], state.CurrentType);
            default:
                throw new ArgumentException("unknown consumer", nameof(consumer));
        }
    }

    private sealed class FoldState(ProgramBuilder builder, TypeRef element, LocalVar item)
    {
        public ProgramBuilder Builder { get; } = builder;
        public List<Stmt> Before { get; } = [];
        public List<Stmt> Body { get; } = [];
        public LocalVar Item { get; } = item;
        public Expr Current { get; set; } = new LocalRef(item);
        public TypeRef CurrentType { get; set; } = element;
        public Expr? Guard { get; set; }
    }
}
