// Part of the statement language of docs/design-stage-composition.md, 3.3.
using System.Collections.Immutable;

namespace Neemle.LinqLite.Core.Code;

/// <summary>
/// Consumer shape 3 of 3.3, measured against the state machine and the duplicated consumer (docs/benchmarks.md): the
/// parts of a flat producer are loops of their own, one after the other, and the consumer is a local function called
/// with each item. The statements of the consumer exist once, over the locals declared before it. An edge of its steps
/// (a dropped item) is the function returning true; a return of the helper from inside it (Any, First, ...) keeps its
/// value in a local and ends the enumeration, the helper returning it after the loops. The array of a static array type
/// is read by index, any other source through its enumerator, taken when the part starts and disposed when it ends.
/// The parts, the order of the calls and of the enumerator events are those of `AppendPrepend.MoveNext`.
/// </summary>
internal sealed class SinkFold
{
    private readonly ProgramBuilder builder;
    private readonly TypeRef returns;
    private readonly LocalVar sink;
    private readonly LevelId parts;
    private (LocalVar Returned, LocalVar Result)? exit;

    private SinkFold(ProgramBuilder builder, TypeRef returns)
    {
        this.builder = builder;
        this.returns = returns;
        sink = builder.NewLocal("sink", ProducerFold.BoolType);
        parts = builder.NewLevel();
    }

    /// <summary>
    /// What a sink does not say, and the state machine folds: a bound that is tested before the next item is asked for
    /// (a Take, the index of ElementAt), and steps between a part of values and the consumer.
    /// </summary>
    internal static bool Takes(List<PipeStep> steps, Consumer consumer, List<ProducerFold.Segment> segments) =>
        consumer is not ConsumeElementAt
        && !steps.Any(step => step is TakeCount)
        && segments.All(segment => segment.Source != null || segment.Steps.Count == 0);

    internal static Folded Fold(ProgramBuilder builder, TypeRef element, List<PipeStep> steps, Consumer consumer,
        List<ProducerFold.Segment> segments)
    {
        var item = builder.NewLocal("item", element);
        var state = new ProducerFold.FoldState(builder, element, item);
        foreach (var step in steps) ProducerFold.ApplyStep(state, step);
        var tail = FoldConsumers.Apply(state, consumer);
        var fold = new SinkFold(builder, tail.Returns);
        var function = new SinkFunction(fold.sink, item, fold.Body(state.Body));
        return ProducerFold.Around(tail, [.. state.Before, .. fold.Enumeration(function, segments), .. tail.After]);
    }

    // The end of the consumer takes the next item, unless every way through it has already returned: a statement after
    // a return would be unreachable code in the consumer's build.
    private ImmutableArray<Stmt> Body(List<Stmt> consumer)
    {
        ImmutableArray<Stmt> body = [.. consumer.SelectMany(Rewrite)];
        return Returns(body) ? body : body.Add(new SinkReturn(true));
    }

    private static bool Returns(ImmutableArray<Stmt> statements) =>
        !statements.IsDefaultOrEmpty && statements[^1] switch
        {
            SinkReturn => true,
            If branch => Returns(branch.Then) && Returns(branch.Else),
            _ => false,
        };

    private IEnumerable<Stmt> Rewrite(Stmt statement) => statement switch
    {
        Edge { Kind: EdgeKind.Next, Level: null } => [new SinkReturn(true)],
        Return { Value: { } value } => Exit(value),
        If branch =>
            [new If(branch.Condition, [.. branch.Then.SelectMany(Rewrite)], [.. branch.Else.SelectMany(Rewrite)])],
        Edge or Return or EnumerateLoop or WhileLoop or TryFinally =>
            throw new ArgumentException("a consumer with a jump or a loop of its own has no sink", nameof(statement)),
        _ => [statement],
    };

    private Stmt[] Exit(Expr value)
    {
        var (returned, result) = exit ??=
            (builder.NewLocal("returned", ProducerFold.BoolType), builder.NewLocal("result", returns));
        return [new Assign(result, value), new Assign(returned, new BoolConst(true)), new SinkReturn(false)];
    }

    // The function and the parts, in one loop that runs once so that an item that ends the enumeration can leave every
    // part from wherever it is; then the return that the consumer asked for from inside the function.
    private List<Stmt> Enumeration(SinkFunction function, List<ProducerFold.Segment> segments)
    {
        List<Stmt> body = [.. segments.SelectMany(Part), builder.NewEdge(EdgeKind.Stop, parts)];
        var loop = new WhileLoop(parts, new BoolConst(true), [.. body]);
        if (exit is not { } left) return [function, loop];
        return
        [
            builder.DeclareLocal(left.Returned, new BoolConst(false)),
            builder.DeclareLocal(left.Result, new DefaultOf(returns)),
            function,
            loop,
            new If(new LocalRef(left.Returned), [new Return(new LocalRef(left.Result))], []),
        ];
    }

    private IEnumerable<Stmt> Part(ProducerFold.Segment segment) =>
        segment.Source is { } source ? Items(segment, source) : segment.Values.Select(Call);

    private Stmt Call(Expr value) =>
        new If(new Unary(UnaryOp.Not, new CallSink(sink, value)), [builder.NewEdge(EdgeKind.Stop, parts)], []);

    private Stmt[] Items(ProducerFold.Segment segment, Enumerate source)
    {
        var current = builder.NewLocal("current", source.Element);
        var inner = ProducerFold.Within(builder, segment, current);
        ImmutableArray<Stmt> each = [.. inner.Body, Call(inner.Current)];
        var level = builder.NewLevel();
        if (source.Kind == SourceKind.Array)
            return [new EnumerateLoop(level, current, source.Source, SourceKind.Array, null, each)];
        var type = new TypeRef($"global::System.Collections.Generic.IEnumerator<{source.Element.Display}>");
        var enumerator = builder.NewLocal("enumerator", type);
        var read = builder.DeclareLocal(current, new CurrentOf(enumerator));
        var loop = new WhileLoop(level, new MoveNextOf(enumerator), [read, .. each]);
        return
        [
            builder.DeclareLocal(enumerator, new GetEnumeratorOf(source.Source, source.Element)),
            new TryFinally([loop], [new DisposeEnumerator(enumerator)]),
        ];
    }
}
