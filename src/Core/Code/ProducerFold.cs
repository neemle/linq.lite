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
        var (leaf, steps) = Flatten(producer);
        if (leaf is Phases phases) return FoldPhases(builder, phases, steps, consumer);
        var source = (Enumerate)leaf;
        var state = new FoldState(builder, source.Element, builder.NewLocal("item", source.Element));
        foreach (var step in steps) ApplyStep(state, step);
        var tail = FoldConsumers.Apply(state, consumer);
        var loop = new EnumerateLoop(builder.NewLevel(), state.Item, source.Source, source.Kind, state.Guard, [.. state.Body]);
        IEnumerable<Stmt> inner = [.. state.Before, loop, .. tail.After];
        Stmt[] body = tail.Finally.IsDefaultOrEmpty ? [.. tail.Prologue, .. inner] : [.. tail.Prologue, new TryFinally([.. inner], tail.Finally)];
        return new Folded([.. body], tail.Returns);
    }

    private static (Producer Leaf, List<PipeStep> Steps) Flatten(Producer producer)
    {
        var steps = new List<PipeStep>();
        var leaf = producer;
        while (leaf is Pipe pipe)
        {
            steps.Insert(0, pipe.Step);
            leaf = pipe.Source;
        }
        if (leaf is not (Enumerate or Phases)) throw new ArgumentException("a producer ends in a leaf", nameof(producer));
        return (leaf, steps);
    }

    // `AppendPrepend1Iterator.MoveNext` and `AppendPrependN.MoveNext` as one loop over a phase counter that presents each item at one program point (the state machine shape of 3.3): the prepended values by index, then the items of the inner producer
    // through an enumerator taken when the first of them is asked for and disposed when it is exhausted, then the appended values by index. The consumer exists once, after the point where the item is known.
    private static Folded FoldPhases(ProgramBuilder builder, Phases phases, List<PipeStep> steps, Consumer consumer)
    {
        var (innerLeaf, innerSteps) = Flatten(phases.Inner);
        if (innerLeaf is not Enumerate source) throw new ArgumentException("the inner producer of Phases is a flat enumeration", nameof(phases));
        var item = builder.NewLocal("item", phases.Element);
        var state = new FoldState(builder, phases.Element, item);
        foreach (var step in steps) ApplyStep(state, step);
        var tail = FoldConsumers.Apply(state, consumer);

        var phase = builder.NewLocal("phase", IntType);
        var index = builder.NewLocal("index", IntType);
        var enumeratorType = new TypeRef($"global::System.Collections.Generic.IEnumerator<{source.Element.Display}>");
        var enumerator = builder.NewLocal("enumerator", enumeratorType);
        var level = builder.NewLevel();
        state.Before.Add(builder.DeclareLocal(phase, new IntConst(phases.Prepended.IsEmpty ? 1 : 0)));
        state.Before.Add(builder.DeclareLocal(index, new IntConst(0)));
        state.Before.Add(builder.DeclareLocal(enumerator, new NullConst()));

        Expr Value(ImmutableArray<Expr> values)
        {
            Expr chosen = values[^1];
            for (var i = values.Length - 2; i >= 0; i--) chosen = new Conditional(new Binary(BinaryOp.Equal, new LocalRef(index), new IntConst(i)), values[i], chosen);
            return chosen;
        }

        Stmt Advance() => new Assign(index, new Binary(BinaryOp.Add, new LocalRef(index), new IntConst(1)));
        Expr Phase(int number) => new Binary(BinaryOp.Equal, new LocalRef(phase), new IntConst(number));
        var appended = phases.Appended.IsEmpty
            ? new Stmt[] { builder.NewEdge(EdgeKind.Stop, level) }
            : [new If(new Binary(BinaryOp.Less, new LocalRef(index), new IntConst(phases.Appended.Length)), [new Assign(item, Value(phases.Appended)), Advance()], [builder.NewEdge(EdgeKind.Stop, level)])];

        // The branch of the inner producer: the enumerator of its source, the item it gives after its own steps, and the end of the phase.
        var x = builder.NewLocal("current", source.Element);
        var innerState = new FoldState(builder, source.Element, x);
        foreach (var step in innerSteps) ApplyStep(innerState, step);
        var exhausted = new List<Stmt> { new DisposeEnumerator(enumerator), new Assign(enumerator, new NullConst()), new Assign(phase, new IntConst(2)), new Assign(index, new IntConst(0)) };
        exhausted.Add(phases.Appended.IsEmpty ? builder.NewEdge(EdgeKind.Stop, level) : builder.NewEdge(EdgeKind.Next, level));
        List<Stmt> branch =
        [
            new If(new IsNull(new LocalRef(enumerator)), [new Assign(enumerator, new GetEnumeratorOf(source.Source, source.Element))], []),
            new If(new Unary(UnaryOp.Not, new MoveNextOf(enumerator)), [.. exhausted], []),
            builder.DeclareLocal(x, new CurrentOf(enumerator)),
            .. innerState.Body,
            new Assign(item, innerState.Current),
        ];
        Stmt[] chain = phases.Appended.IsEmpty && phases.Prepended.IsEmpty
            ? [.. branch]
            : [new If(Phase(1), [.. branch], [.. appended])];
        if (!phases.Prepended.IsEmpty)
        {
            var prepended = new If(new Binary(BinaryOp.Less, new LocalRef(index), new IntConst(phases.Prepended.Length)),
                [new Assign(item, Value(phases.Prepended)), Advance()],
                [new Assign(phase, new IntConst(1)), new Assign(index, new IntConst(0)), builder.NewEdge(EdgeKind.Next, level)]);
            chain = [new If(Phase(0), [prepended], [.. chain])];
        }
        List<Stmt> loopBody = [builder.DeclareLocal(item, new DefaultOf(phases.Element)), .. chain, .. state.Body];
        var loop = new WhileLoop(level, state.Guard ?? new BoolConst(true), [.. loopBody]);
        var dispose = new If(new IsNull(new LocalRef(enumerator), Negated: true), [new DisposeEnumerator(enumerator)], []);
        var guarded = new TryFinally([loop], [dispose]);
        IEnumerable<Stmt> inner = [.. state.Before, guarded, .. tail.After];
        Stmt[] body = tail.Finally.IsDefaultOrEmpty ? [.. tail.Prologue, .. inner] : [.. tail.Prologue, new TryFinally([.. inner], tail.Finally)];
        return new Folded([.. body], tail.Returns);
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
