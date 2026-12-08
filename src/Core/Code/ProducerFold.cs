// Part of the statement language of docs/design-stage-composition.md, 3.3.
using System.Collections.Immutable;

namespace Neemle.LinqLite.Core.Code;

/// <summary>
/// Folds a producer with a consumer into the statements of a helper body: the counters of Skip and Take, the loop over the leaf with the guard of the Take counters, the per-item steps in chain order with typed edges, the consumer at the end of
/// the chain, and what the consumer does after the last item. The edges are Next (a dropped item); the labels and jumps come from the emitter.
/// </summary>
public static class ProducerFold
{
    internal static readonly TypeRef IntType = new("int");
    internal static readonly TypeRef BoolType = new("bool");

    public static Folded Fold(ProgramBuilder builder, Producer producer, Consumer consumer)
    {
        var (source, steps) = Flatten(producer);
        var state = new FoldState(builder, source.Element, builder.NewLocal("item", source.Element));
        foreach (var step in steps) ApplyStep(state, step);
        var tail = FoldConsumers.Apply(state, consumer);
        var loop = new EnumerateLoop(builder.NewLevel(), state.Item, source.Source, source.Kind, state.Guard, [.. state.Body]);
        IEnumerable<Stmt> inner = [.. state.Before, loop, .. tail.After];
        Stmt[] body = tail.Finally.IsDefaultOrEmpty ? [.. tail.Prologue, .. inner] : [.. tail.Prologue, new TryFinally([.. inner], tail.Finally)];
        return new Folded([.. body], tail.Returns);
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
                Expr called = new CallSlot(filter.Slot, [state.Current]);
                state.Body.Add(new If(filter.Negate ? called : new Unary(UnaryOp.Not, called), [state.Builder.NewEdge(EdgeKind.Next)], []));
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

    /// <summary>The mutable state of one fold: the statements before the loop and in its body, the guard, and the expression the next step reads.</summary>
    internal sealed class FoldState(ProgramBuilder builder, TypeRef element, LocalVar item)
    {
        public ProgramBuilder Builder { get; } = builder;
        public List<Stmt> Before { get; } = [];
        public List<Stmt> Body { get; } = [];
        public LocalVar Item { get; } = item;
        public Expr Current { get; set; } = new LocalRef(item);
        public TypeRef CurrentType { get; set; } = element;
        public Expr? Guard { get; set; }
    }

    /// <summary>What a consumer adds around the loop: statements before everything (a builder declared outside its try), the statements after the loop, those of a finally block, and the type the helper returns.</summary>
    internal sealed record Tail(ImmutableArray<Stmt> Prologue, ImmutableArray<Stmt> After, ImmutableArray<Stmt> Finally, TypeRef Returns);
}
