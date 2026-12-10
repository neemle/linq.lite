// Select.SpeedOpt.cs, v10.0.0 (MIT, (c) .NET Foundation and Contributors; see THIRD-PARTY-NOTICES.md): the answers of ArraySelectIterator, ListSelectIterator and IListSelectIterator, which read their source by index and never take an enumerator.
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Core.Rules;

/// <summary>
/// The answers of the three indexed Select classes (3.4, rung `Iterator`): the count is read once when the answer starts (an array has its length), an element is read by index and selected once, and `GetCount(onlyIfCheap: true)` is the count without a selector call.
/// An array is empty only in the form the BCL returns as `[]`, whose answers are the answers of zero items, written here as the check of the length.
/// </summary>
internal static class IndexedAnswers
{
    private static SourceKind Kind(IterNode node) => node.IsArray ? SourceKind.Array : SourceKind.List;

    private static Expr Count(AnswerContext c, IterNode node) => new ReadCount(c.SourceRef, Kind(node));

    /// <summary>The cheap count of an indexed select: the length of the array or the Count of the list it reads, no selector called.</summary>
    internal static Expr CountOf(AnswerContext c, IterNode node) => Count(c, node);

    internal static Expr FirstOf(AnswerContext c, IterNode node) => Selected(c, node, new IntConst(0));

    private static Expr At(AnswerContext c, IterNode node, Expr index) => new ReadAt(c.SourceRef, index, Kind(node));

    private static Expr Selected(AnswerContext c, IterNode node, Expr index) => AnswerContext.Select(node.Selectors, At(c, node, index));

    private static Folded Done(TypeRef returns, params Stmt[] body) => new([.. body], returns);

    private static LocalVar Local(AnswerContext c, string hint, TypeRef type) => c.Builder.NewLocal(hint, type);

    // GetCount(false): every element is selected once, in order, and the count read at the start is the answer. (List and IList read the count first and the element by index at each step, as the BCL does.)
    internal static Folded GetCount(AnswerContext c, IterNode node)
    {
        var count = Local(c, "count", AnswerContext.Int);
        var index = Local(c, "index", AnswerContext.Int);
        var selected = Local(c, "selected", AnswerContext.T(node.Output));
        var step = new Stmt[] { c.Builder.DeclareLocal(selected, Selected(c, node, new LocalRef(index))), new Assign(index, new Binary(BinaryOp.Add, new LocalRef(index), new IntConst(1))) };
        var loop = new WhileLoop(c.Builder.NewLevel(), new Binary(BinaryOp.Less, new LocalRef(index), new LocalRef(count)), [.. step]);
        return Done(AnswerContext.Int, c.Builder.DeclareLocal(count, Count(c, node)), c.Builder.DeclareLocal(index, new IntConst(0)), loop, new Return(new LocalRef(count)));
    }

    // GetCount(true), which is what Any asks first: the count and no selector call.
    internal static Folded Any(AnswerContext c, IterNode node) =>
        Done(AnswerContext.Bool, new Return(new Binary(BinaryOp.NotEqual, Count(c, node), new IntConst(0))));

    private static Stmt Missing(AnswerContext c, IterNode node, bool orDefault, ThrowKind kind, string? parameter) =>
        orDefault ? new Return(new DefaultOf(AnswerContext.T(node.Output))) : new Throw(kind, parameter);

    internal static Folded First(AnswerContext c, IterNode node, bool orDefault) =>
        Done(AnswerContext.T(node.Output), new If(new Binary(BinaryOp.NotEqual, Count(c, node), new IntConst(0)), [new Return(Selected(c, node, new IntConst(0)))], []), Missing(c, node, orDefault, ThrowKind.NoElements, null));

    // TryGetLast: the count is read once and the last element is the one before it.
    internal static Folded Last(AnswerContext c, IterNode node, bool orDefault)
    {
        var length = Local(c, "length", AnswerContext.Int);
        var last = new Binary(BinaryOp.Subtract, new LocalRef(length), new IntConst(1));
        var found = new If(new Binary(BinaryOp.NotEqual, new LocalRef(length), new IntConst(0)), [new Return(Selected(c, node, last))], []);
        return Done(AnswerContext.T(node.Output), c.Builder.DeclareLocal(length, Count(c, node)), found, Missing(c, node, orDefault, ThrowKind.NoElements, null));
    }

    // TryGetElementAt: one unsigned comparison against the count (a negative index is a large unsigned one), then the element by index.
    internal static Folded ElementAt(AnswerContext c, IterNode node, bool orDefault)
    {
        var inRange = new Binary(BinaryOp.UnsignedLess, c.ValueRef, Count(c, node));
        return Done(AnswerContext.T(node.Output), new If(inRange, [new Return(Selected(c, node, c.ValueRef))], []), Missing(c, node, orDefault, ThrowKind.ArgumentOutOfRange, "index"));
    }

    // Contains of a List or IList select: the count read once, the element read by index and selected at each step.
    internal static Folded Contains(AnswerContext c, IterNode node)
    {
        var count = Local(c, "count", AnswerContext.Int);
        var index = Local(c, "index", AnswerContext.Int);
        var equal = new If(new EqDefault(AnswerContext.T(node.Output), Selected(c, node, new LocalRef(index)), c.ValueRef), [new Return(new BoolConst(true))], []);
        var loop = new WhileLoop(c.Builder.NewLevel(), new Binary(BinaryOp.Less, new LocalRef(index), new LocalRef(count)), [equal, new Assign(index, new Binary(BinaryOp.Add, new LocalRef(index), new IntConst(1)))]);
        return Done(AnswerContext.Bool, c.Builder.DeclareLocal(count, Count(c, node)), c.Builder.DeclareLocal(index, new IntConst(0)), loop, new Return(new BoolConst(false)));
    }

    // ToArray: nothing for an empty source (the shared empty array), else one array of the count with each element selected into its place. A List reads a snapshot span, an IList reads the interface by index; both read the count once.
    internal static Folded ToArray(AnswerContext c, IterNode node)
    {
        var (prologue, source) = Snapshot(c, node);
        var length = Local(c, "length", AnswerContext.Int);
        var results = Local(c, "results", AnswerContext.ArrayOf(node.Output));
        var index = Local(c, "index", AnswerContext.Int);
        var empty = new If(new Binary(BinaryOp.Equal, new LocalRef(length), new IntConst(0)), [new Return(new EmptyArrayOf(AnswerContext.T(node.Output)))], []);
        var fill = new WhileLoop(c.Builder.NewLevel(), new Binary(BinaryOp.Less, new LocalRef(index), new LocalRef(length)), [new WriteAt(new LocalRef(results), new LocalRef(index), AnswerContext.Select(node.Selectors, source(new LocalRef(index))), SourceKind.Array), new Assign(index, new Binary(BinaryOp.Add, new LocalRef(index), new IntConst(1)))]);
        var declare = new Stmt[] { c.Builder.DeclareLocal(length, CountOf(c, node, prologue)), empty, c.Builder.DeclareLocal(results, new NewArray(AnswerContext.T(node.Output), new LocalRef(length))), c.Builder.DeclareLocal(index, new IntConst(0)), fill, new Return(new LocalRef(results)) };
        return Done(AnswerContext.ArrayOf(node.Output), [.. prologue, .. declare]);
    }

    // ToList: a list of the exact capacity, filled in order. The BCL writes the elements into the counted list; the elements and the calls are the same.
    internal static Folded ToList(AnswerContext c, IterNode node)
    {
        var (prologue, source) = Snapshot(c, node);
        var length = Local(c, "length", AnswerContext.Int);
        var results = Local(c, "results", AnswerContext.ListOf(node.Output));
        var index = Local(c, "index", AnswerContext.Int);
        var fill = new WhileLoop(c.Builder.NewLevel(), new Binary(BinaryOp.Less, new LocalRef(index), new LocalRef(length)), [new ListAdd(results, AnswerContext.Select(node.Selectors, source(new LocalRef(index)))), new Assign(index, new Binary(BinaryOp.Add, new LocalRef(index), new IntConst(1)))]);
        var declare = new Stmt[] { c.Builder.DeclareLocal(length, CountOf(c, node, prologue)), c.Builder.DeclareLocal(results, new NewList(AnswerContext.T(node.Output), new LocalRef(length))), c.Builder.DeclareLocal(index, new IntConst(0)), fill, new Return(new LocalRef(results)) };
        return Done(AnswerContext.ListOf(node.Output), [.. prologue, .. declare]);
    }

    // The source the fill reads: the array itself, a span of the List taken once, or the IList read by index.
    private static (List<Stmt> Prologue, Func<Expr, Expr> Read) Snapshot(AnswerContext c, IterNode node)
    {
        var prologue = new List<Stmt>();
        if (node.Class == BclClass.ListSelectIterator)
        {
            var span = Local(c, "span", new TypeRef(RuntimeNames.SpanOf(node.Input.Display)));
            prologue.Add(c.Builder.DeclareLocal(span, new ListAsSpan(c.SourceRef, AnswerContext.T(node.Input))));
            return (prologue, index => new ReadAt(new LocalRef(span), index, SourceKind.Array));
        }
        return (prologue, index => At(c, node, index));
    }

    private static Expr CountOf(AnswerContext c, IterNode node, List<Stmt> prologue)
    {
        if (node.Class != BclClass.ListSelectIterator) return Count(c, node);
        return new ReadCount(new LocalRef(((Declare)prologue[0]).Local), SourceKind.Array);
    }
}
