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
        if (leaf is Phases or OrDefault) return FoldPhases(builder, leaf, steps, consumer);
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
        if (leaf is not (Enumerate or Phases or OrDefault)) throw new ArgumentException("a producer ends in a leaf", nameof(producer));
        return (leaf, steps);
    }

    /// <summary>One part of the sequence of phases: the values of an Append, a Prepend or a DefaultIfEmpty, or the items of the one source, with the steps that lie between the part and the consumer's own (a select or a where over an iterator that wraps another).</summary>
    private sealed record Segment(ImmutableArray<Expr> Values, Enumerate? Source, TypeRef Element, List<PipeStep> Steps, LocalVar? SkipWhenSeen = null, LocalVar? KeepOpenUnlessSeen = null);

    // The parts in the order the iterators read them: an AppendPrepend that wraps a select or a where over another AppendPrepend reads the prepended values of the outer one, then the inner one's prepended values, the source, the inner one's appended values (each
    // through the steps of the select or where), then the appended values of the outer one. A DefaultIfEmpty reads what it wraps and, when no item came out of it, its default value.
    private static void Collect(ProgramBuilder builder, Producer producer, List<PipeStep> above, List<Segment> segments, List<LocalVar> flags)
    {
        var (leaf, steps) = Flatten(producer);
        List<PipeStep> within = [.. steps, .. above];
        switch (leaf)
        {
            case Enumerate source:
                segments.Add(new Segment([], source, source.Element, within));
                break;
            case Phases phases:
                if (!phases.Prepended.IsEmpty) segments.Add(new Segment(phases.Prepended, null, phases.Element, within));
                Collect(builder, phases.Inner, within, segments, flags);
                if (!phases.Appended.IsEmpty) segments.Add(new Segment(phases.Appended, null, phases.Element, within));
                break;
            case OrDefault defaults:
                var seen = builder.NewLocal("seen", BoolType);
                flags.Add(seen);
                var first = segments.Count;
                Collect(builder, defaults.Inner, [new MarkSeen(seen), .. within], segments, flags);
                // The source's own enumerator is closed when the iterator is asked for the item after the default one, not before it (DefaultIfEmpty.cs, state 1 and -1); an iterator in between has closed it when it ended.
                if (segments.Count == first + 1 && segments[first].Source != null && segments[first].Steps.Count == within.Count + 1) segments[first] = segments[first] with { KeepOpenUnlessSeen = seen };
                segments.Add(new Segment([defaults.Default], null, defaults.Element, within, SkipWhenSeen: seen));
                break;
            default:
                throw new ArgumentException("the leaf of a producer is not a part of phases", nameof(producer));
        }
    }

    // `AppendPrepend1Iterator.MoveNext` and `AppendPrependN.MoveNext` as one loop over a phase counter that presents each item at one program point (the state machine shape of 3.3): the prepended values by index, then the items of the inner producer
    // through an enumerator taken when the first of them is asked for and disposed when it is exhausted, then the appended values by index. The consumer exists once, after the point where the item is known. When the inner producer holds another
    // AppendPrepend, its parts follow the same counter, each with the steps between it and this one. `DefaultIfEmptyIterator.MoveNext` is the same loop with one more part, the default value, which is skipped when an item went by.
    private static Folded FoldPhases(ProgramBuilder builder, Producer root, List<PipeStep> steps, Consumer consumer)
    {
        var segments = new List<Segment>();
        var flags = new List<LocalVar>();
        Collect(builder, root, [], segments, flags);
        if (segments.Count(s => s.Source != null) != 1) throw new ArgumentException("the phases read one source", nameof(root));
        var source = segments.Single(s => s.Source != null).Source!;
        var elementType = root is Phases ph ? ph.Element : ((OrDefault)root).Element;
        if (root is Phases flat && flags.Count == 0 && !steps.Any(s => s is TakeCount) && segments.All(s => s.Source != null || s.Steps.Count == 0) && FoldSink(builder, flat, steps, consumer, segments) is { } sunk) return sunk;
        var item = builder.NewLocal("item", elementType);
        var state = new FoldState(builder, elementType, item);
        foreach (var step in steps) ApplyStep(state, step);
        var tail = FoldConsumers.Apply(state, consumer);

        var phase = builder.NewLocal("phase", IntType);
        var index = builder.NewLocal("index", IntType);
        var enumeratorType = new TypeRef($"global::System.Collections.Generic.IEnumerator<{source.Element.Display}>");
        var enumerator = builder.NewLocal("enumerator", enumeratorType);
        // An array whose static type is an array is read by index: no user code runs, no version is checked and the order is the order of the enumerator, so the enumerator would only be an interface call per item and an allocation (3.3, measured).
        var byIndex = source.Kind == SourceKind.Array;
        var level = builder.NewLevel();
        state.Before.Add(builder.DeclareLocal(phase, new IntConst(0)));
        state.Before.Add(builder.DeclareLocal(index, new IntConst(0)));
        if (!byIndex) state.Before.Add(builder.DeclareLocal(enumerator, new NullConst()));
        foreach (var flag in flags) state.Before.Add(builder.DeclareLocal(flag, new BoolConst(false)));

        Expr Value(ImmutableArray<Expr> values)
        {
            Expr chosen = values[^1];
            for (var i = values.Length - 2; i >= 0; i--) chosen = new Conditional(new Binary(BinaryOp.Equal, new LocalRef(index), new IntConst(i)), values[i], chosen);
            return chosen;
        }

        Stmt Advance() => new Assign(index, new Binary(BinaryOp.Add, new LocalRef(index), new IntConst(1)));
        Expr Phase(int number) => new Binary(BinaryOp.Equal, new LocalRef(phase), new IntConst(number));
        IEnumerable<Stmt> Close() => byIndex ? [] : [new If(new IsNull(new LocalRef(enumerator), Negated: true), [new DisposeEnumerator(enumerator), new Assign(enumerator, new NullConst())], [])];

        // The steps of a part run on the item it gives, before the item is the one the consumer's steps see.
        List<Stmt> Through(Segment segment, LocalVar x)
        {
            var inner = new FoldState(builder, segment.Element, x);
            foreach (var step in segment.Steps)
            {
                if (step is SkipCount or TakeCount) throw new ArgumentException("a Skip or a Take between phases is not written yet", nameof(root));
                ApplyStep(inner, step);
            }
            return [.. inner.Body, new Assign(item, inner.Current)];
        }

        // What a part does when it has no more items: the next part is started, or the loop ends after the last (a source left open by a DefaultIfEmpty is closed there).
        List<Stmt> Leave(int number, bool last, params Stmt[] first)
        {
            List<Stmt> done = [.. first];
            if (segments[number].SkipWhenSeen != null) done.AddRange(Close());
            if (last) done.Add(builder.NewEdge(EdgeKind.Stop, level));
            else { done.Add(new Assign(phase, new IntConst(number + 1))); done.Add(new Assign(index, new IntConst(0))); done.Add(builder.NewEdge(EdgeKind.Next, level)); }
            return done;
        }

        Stmt[] Branch(int number)
        {
            var segment = segments[number];
            var last = number == segments.Count - 1;
            if (segment.Source != null)
            {
                // The branch of the source: the enumerator of it, taken when first asked for, the item it gives after its own steps, and the end of the part.
                var x = builder.NewLocal("current", source.Element);
                if (byIndex)
                {
                    var atEnd = new Binary(BinaryOp.GreaterOrEqual, new LocalRef(index), new ReadCount(source.Source, SourceKind.Array));
                    return
                    [
                        new If(atEnd, [.. Leave(number, last)], []),
                        builder.DeclareLocal(x, new ReadAt(source.Source, new LocalRef(index), SourceKind.Array)),
                        Advance(),
                        .. Through(segment, x),
                    ];
                }
                var closed = new Stmt[] { new DisposeEnumerator(enumerator), new Assign(enumerator, new NullConst()) };
                var exhausted = segment.KeepOpenUnlessSeen is { } seen ? Leave(number, last, new If(new LocalRef(seen), [.. closed], [])) : Leave(number, last, closed);
                return
                [
                    new If(new IsNull(new LocalRef(enumerator)), [new Assign(enumerator, new GetEnumeratorOf(source.Source, source.Element))], []),
                    new If(new Unary(UnaryOp.Not, new MoveNextOf(enumerator)), [.. exhausted], []),
                    builder.DeclareLocal(x, new CurrentOf(enumerator)),
                    .. Through(segment, x),
                ];
            }
            Expr open = new Binary(BinaryOp.Less, new LocalRef(index), new IntConst(segment.Values.Length));
            if (segment.SkipWhenSeen != null) open = new Binary(BinaryOp.And, new Unary(UnaryOp.Not, new LocalRef(segment.SkipWhenSeen)), open);
            if (segment.Steps.Count == 0)
                return [new If(open, [new Assign(item, Value(segment.Values)), Advance()], [.. Leave(number, last)])];
            var value = builder.NewLocal("value", segment.Element);
            return [new If(open, [builder.DeclareLocal(value, Value(segment.Values)), Advance(), .. Through(segment, value)], [.. Leave(number, last)])];
        }

        Stmt[] chain = Branch(segments.Count - 1);
        for (var number = segments.Count - 2; number >= 0; number--) chain = [new If(Phase(number), [.. Branch(number)], [.. chain])];
        List<Stmt> loopBody = [builder.DeclareLocal(item, new DefaultOf(elementType)), .. chain, .. state.Body];
        var loop = new WhileLoop(level, state.Guard ?? new BoolConst(true), [.. loopBody]);
        Stmt guarded = byIndex ? loop : new TryFinally([loop], [.. Close()]);
        IEnumerable<Stmt> inner = [.. state.Before, guarded, .. tail.After];
        Stmt[] body = tail.Finally.IsDefaultOrEmpty ? [.. tail.Prologue, .. inner] : [.. tail.Prologue, new TryFinally([.. inner], tail.Finally)];
        return new Folded([.. body], tail.Returns);
    }

    // Consumer shape 3 of 3.3, measured against the state machine and the duplicated consumer (docs/benchmarks.md): the parts of a flat producer are loops of their own, one after the other, and the consumer is a local function called with each item.
    // The consumer's statements exist once, over the locals declared before it; an edge of the consumer's steps (a dropped item) is the function returning true, and a return of the helper from inside it (Any, First, ...) keeps its value in a local
    // and ends the enumeration, the helper returning it after the loops. The array of a static array type is read by index, any other source through its enumerator, taken when the part starts and disposed when it ends. The parts, the order of the
    // calls and of the enumerator events are those of `AppendPrepend.MoveNext`. Null when the consumer or the producer is not of this shape (a Take bound, a guard of the consumer): the state machine of FoldPhases then folds it.
    private static Folded? FoldSink(ProgramBuilder builder, Phases root, List<PipeStep> steps, Consumer consumer, List<Segment> segments)
    {
        var elementType = root.Element;
        var item = builder.NewLocal("item", elementType);
        var state = new FoldState(builder, elementType, item);
        foreach (var step in steps) ApplyStep(state, step);
        var tail = FoldConsumers.Apply(state, consumer);
        if (state.Guard != null) return null;

        var sink = builder.NewLocal("sink", BoolType);
        var outer = builder.NewLevel();
        LocalVar? returned = null, result = null;
        var supported = true;
        IEnumerable<Stmt> Sinkify(Stmt statement)
        {
            switch (statement)
            {
                case Edge { Kind: EdgeKind.Next, Level: null }: return [new SinkReturn(true)];
                case Return { Value: { } value }:
                    returned ??= builder.NewLocal("returned", BoolType);
                    result ??= builder.NewLocal("result", tail.Returns);
                    return [new Assign(result, value), new Assign(returned, new BoolConst(true)), new SinkReturn(false)];
                case If branch: return [new If(branch.Condition, [.. branch.Then.SelectMany(Sinkify)], [.. branch.Else.SelectMany(Sinkify)])];
                case Edge or Return or EnumerateLoop or WhileLoop or TryFinally: supported = false; return [];
                default: return [statement];
            }
        }
        List<Stmt> body = [.. state.Body.SelectMany(Sinkify)];
        if (!supported) return null;
        // The end of the consumer takes the next item, unless every way through it has already returned (a statement after a return would be unreachable code in the consumer's build).
        static bool Returns(IReadOnlyList<Stmt> statements) => statements.Count != 0 && (statements[^1] is SinkReturn || statements[^1] is If { Then.IsDefaultOrEmpty: false, Else.IsDefaultOrEmpty: false } branch && Returns(branch.Then) && Returns(branch.Else));
        if (!Returns(body)) body.Add(new SinkReturn(true));

        Stmt Call(Expr value) => new If(new Unary(UnaryOp.Not, new CallSink(sink, value)), [builder.NewEdge(EdgeKind.Stop, outer)], []);
        var parts = new List<Stmt>();
        foreach (var segment in segments)
        {
            if (segment.Source == null)
            {
                foreach (var value in segment.Values) parts.Add(Call(value));
                continue;
            }
            var source = segment.Source;
            var x = builder.NewLocal("current", source.Element);
            var inner = new FoldState(builder, segment.Element, x);
            foreach (var step in segment.Steps)
            {
                if (step is SkipCount or TakeCount) throw new ArgumentException("a Skip or a Take between phases is not written yet", nameof(root));
                ApplyStep(inner, step);
            }
            List<Stmt> each = [.. inner.Body, Call(inner.Current)];
            var level = builder.NewLevel();
            if (source.Kind == SourceKind.Array)
            {
                parts.Add(new EnumerateLoop(level, x, source.Source, SourceKind.Array, null, [.. each]));
                continue;
            }
            var enumerator = builder.NewLocal("enumerator", new TypeRef($"global::System.Collections.Generic.IEnumerator<{source.Element.Display}>"));
            parts.Add(builder.DeclareLocal(enumerator, new GetEnumeratorOf(source.Source, source.Element)));
            parts.Add(new TryFinally([new WhileLoop(level, new MoveNextOf(enumerator), [builder.DeclareLocal(x, new CurrentOf(enumerator)), .. each])], [new DisposeEnumerator(enumerator)]));
        }
        parts.Add(builder.NewEdge(EdgeKind.Stop, outer));

        List<Stmt> within = [.. state.Before];
        if (returned != null && result != null)
        {
            within.Add(builder.DeclareLocal(returned, new BoolConst(false)));
            within.Add(builder.DeclareLocal(result, new DefaultOf(tail.Returns)));
        }
        within.Add(new SinkFunction(sink, item, [.. body]));
        within.Add(new WhileLoop(outer, new BoolConst(true), [.. parts]));
        if (returned != null && result != null) within.Add(new If(new LocalRef(returned), [new Return(new LocalRef(result))], []));
        within.AddRange(tail.After);
        Stmt[] all = tail.Finally.IsDefaultOrEmpty ? [.. tail.Prologue, .. within] : [.. tail.Prologue, new TryFinally([.. within], tail.Finally)];
        return new Folded([.. all], tail.Returns);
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
            case MarkSeen mark:
                state.Body.Add(new Assign(mark.Flag, new BoolConst(true)));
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
