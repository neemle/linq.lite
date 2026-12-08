// AppendPrepend.cs and AppendPrepend.SpeedOpt.cs, v10.0.0 (MIT, (c) .NET Foundation and Contributors; see THIRD-PARTY-NOTICES.md): what an AppendPrepend1Iterator and an AppendPrependN answer themselves (GetCount, TryGetFirst, TryGetLast,
// TryGetElementAt, Contains), written as the BCL writes them: the count of the sequence they wrap plus their values, a first or a last item that the wrapped sequence is asked for only when the value does not answer, the values tested before the sequence.
using System.Collections.Immutable;
using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Core.Rules;

internal static class AppendPrependAnswers
{
    internal static bool Answers(Terminal terminal) => terminal is CountT { Predicate: null } or AnyT { Predicate: null } or FirstT { Predicate: null } or LastT { Predicate: null } or ElementAtT or ContainsT;

    internal static (Folded, string) Compile(AnswerContext c, IterNode ap)
    {
        // A wrapped source that is a collection by its static type is asked through its interfaces, which the static type fixes; any other is asked by its run-time class.
        if (ap.Inner == null && c.Plan.Source is not (ArraySource or ListSource or UserSealedIListSource or OpaqueSource { IsList: true }))
            throw new RuleStop(new Reason(new BclRef("AppendPrepend.SpeedOpt.cs", Member(ap)), "the iterator asks the sequence it wraps for its count, its first item or Contains, and which of those it can answer without enumerating depends on the run-time class of a source whose static type does not tell it"), null);
        return c.Plan.Terminal switch
        {
            CountT => (Count(c, ap), "AppendPrepend.GetCount(onlyIfCheap: false): the count of what it wraps plus its values"),
            AnyT => Any(c, ap),
            FirstT t => First(c, ap, t.OrDefault),
            LastT t => Last(c, ap, t.OrDefault),
            ElementAtT t => ElementAt(c, ap, t.OrDefault),
            ContainsT => Contains(c, ap),
            _ => throw new RuleStop(null, "the terminal is not registered"),
        };
    }

    internal static string Member(IterNode ap) => ap.Class == BclClass.AppendPrepend1Iterator ? "AppendPrepend1Iterator" : "AppendPrependN";

    private static int Values(IterNode ap) => ap.Prepended.Length + ap.Appended.Length;

    private static bool Appending1(IterNode ap) => ap.Class == BclClass.AppendPrepend1Iterator && ap.Appended.Length == 1;

    private static bool Prepending1(IterNode ap) => ap.Class == BclClass.AppendPrepend1Iterator && ap.Prepended.Length == 1;

    private static TypeRef Of(AnswerContext c, string name) => new($"global::System.Collections.Generic.{name}<{c.Plan.Source.Element.Display}>");

    private static LocalVar Interface(AnswerContext c, string name, List<Stmt> statements)
    {
        var local = c.Builder.NewLocal(name == "ICollection" ? "collection" : "list", Of(c, name));
        statements.Add(c.Builder.DeclareLocal(local, new AsType(c.SourceRef, local.Type)));
        return local;
    }

    private static Expr Count(LocalVar collection) => new ReadCount(new LocalRef(collection), SourceKind.List);

    private static Expr Plus(Expr count, int values) => new Binary(BinaryOp.Add, count, new IntConst(values));

    // `_source.Count() + n`: the iterator it wraps gives GetCount(false), any other sequence its Count (the interface member of a collection).
    private static ImmutableArray<Stmt> CountOf(AnswerContext c, IterNode ap, Func<Expr, Expr> use)
    {
        if (ap.Inner != null) return Rewrite(Ladders.Count(c, ap.Inner).Item1.Body, s => s is Return { Value: { } value } ? new Return(use(Plus(value, Values(ap)))) : s);
        var statements = new List<Stmt>();
        var collection = Interface(c, "ICollection", statements);
        statements.Add(new Return(use(Plus(Count(collection), Values(ap)))));
        return [.. statements];
    }

    private static Folded Count(AnswerContext c, IterNode ap) => new(CountOf(c, ap, e => e), AnswerContext.Int);

    private static (Folded, string) Any(AnswerContext c, IterNode ap)
    {
        // AnyAll.cs: GetCount(onlyIfCheap: true) first (a collection or a select over an indexed source has a cheap count), then TryGetFirst, which for these iterators finds an item.
        var cheap = ap.Inner == null || ap.Inner.IsIndexedSelect;
        if (!cheap) return (Streams.Fold(c, ap, ListAccess.Enumerator, new ConsumeAny()), "AnyAll.cs: GetCount(onlyIfCheap: true) is -1, then TryGetFirst");
        if (ap.Inner == null) return (new Folded(CountOf(c, ap, e => new Binary(BinaryOp.NotEqual, e, new IntConst(0))), AnswerContext.Bool), "AppendPrepend.GetCount(onlyIfCheap: true): the count of the collection it wraps plus its values");
        var inner = ap.Inner;
        Expr count = new ReadCount(c.SourceRef, inner.IsArray ? SourceKind.Array : SourceKind.List);
        return (new Folded([new Return(new Binary(BinaryOp.NotEqual, Plus(count, Values(ap)), new IntConst(0)))], AnswerContext.Bool), "AppendPrepend.GetCount(onlyIfCheap: true): the cheap count of the select it wraps plus its values");
    }

    private static (Folded, string) First(AnswerContext c, IterNode ap, bool orDefault)
    {
        var element = AnswerContext.T(ap.Output);
        // AppendPrepend1Iterator.TryGetFirst: a prepended value is the first item without asking the sequence; an appended value only after the sequence has none, and the sequence is asked as the BCL asks it: a list through its count and its
        // first item, an iterator by its own TryGetFirst.
        if (Appending1(ap)) return (new Folded(FirstOfWrapped(c, ap), element), "AppendPrepend1Iterator.TryGetFirst: what the sequence gives first, else the appended value");
        return (Streams.Fold(c, ap, ListAccess.Enumerator, new ConsumeFirst(orDefault)), Prepending1(ap) ? "AppendPrepend1Iterator.TryGetFirst: the prepended value" : "Iterator.TryGetFirst: the enumerator");
    }

    // `first = _source.TryGetFirst(out found); if (found) return first; return item;` for an AppendPrepend1Iterator that appends.
    private static ImmutableArray<Stmt> FirstOfWrapped(AnswerContext c, IterNode ap)
    {
        var item = c.OperatorValue(ap.Appended[0]);
        if (ap.Inner != null) return Rewrite(Ladders.First(c, ap.Inner, false).Item1.Body, s => s is Throw { Kind: ThrowKind.NoElements } ? new Return(item) : s);
        var statements = new List<Stmt>();
        var list = Interface(c, "IList", statements);
        statements.Add(new If(new Binary(BinaryOp.Greater, Count(list), new IntConst(0)), [new Return(new ReadAt(new LocalRef(list), new IntConst(0), SourceKind.List))], []));
        statements.Add(new Return(item));
        return [.. statements];
    }

    private static (Folded, string) Last(AnswerContext c, IterNode ap, bool orDefault)
    {
        var element = AnswerContext.T(ap.Output);
        if (Appending1(ap)) return (new Folded([new Return(c.OperatorValue(ap.Appended[0]))], element), "AppendPrepend1Iterator.TryGetLast: the appended value");
        if (!Prepending1(ap)) return (Streams.Fold(c, ap, ListAccess.Enumerator, new ConsumeLast(orDefault)), "Iterator.TryGetLast: the enumerator");
        // A prepended value: the last item of the sequence it wraps, the value when that has none.
        var item = c.OperatorValue(ap.Prepended[0]);
        if (ap.Inner != null) return (new Folded(Rewrite(Ladders.Last(c, ap.Inner, false).Item1.Body, s => s is Throw { Kind: ThrowKind.NoElements } ? new Return(item) : s), element), "AppendPrepend1Iterator.TryGetLast: the last item of the iterator it wraps, else the prepended value");
        var statements = new List<Stmt>();
        var list = Interface(c, "IList", statements);
        var count = c.Builder.NewLocal("count", AnswerContext.Int);
        statements.Add(c.Builder.DeclareLocal(count, Count(list)));
        statements.Add(new If(new Binary(BinaryOp.Greater, new LocalRef(count), new IntConst(0)), [new Return(new ReadAt(new LocalRef(list), new Binary(BinaryOp.Subtract, new LocalRef(count), new IntConst(1)), SourceKind.List))], []));
        statements.Add(new Return(item));
        return (new Folded([.. statements], element), "AppendPrepend1Iterator.TryGetLast: the last item of the list, else the prepended value");
    }

    private static (Folded, string) ElementAt(AnswerContext c, IterNode ap, bool orDefault)
    {
        var element = AnswerContext.T(ap.Output);
        if (Appending1(ap))
        {
            // Iterator.TryGetElementAt: index 0 is TryGetFirst (which this iterator overrides), any other index is read by enumerating.
            var stream = Streams.Fold(c, ap, ListAccess.Enumerator, new ConsumeElementAt(c.ValueRef, orDefault));
            return (new Folded([new If(new Binary(BinaryOp.Equal, c.ValueRef, new IntConst(0)), [.. FirstOfWrapped(c, ap)], []), .. stream.Body], element), "AppendPrepend1Iterator.TryGetFirst for index 0, else the enumerator");
        }
        if (!Prepending1(ap)) return (Streams.Fold(c, ap, ListAccess.Enumerator, new ConsumeElementAt(c.ValueRef, orDefault)), "Iterator.TryGetElementAt: the enumerator");
        // AppendPrepend1Iterator.TryGetElementAt for a prepended value: index 0 is the value, any other index is asked of the sequence it wraps, one less.
        var index = c.ValueRef;
        var item = c.OperatorValue(ap.Prepended[0]);
        var statements = new List<Stmt> { new If(new Binary(BinaryOp.Equal, index, new IntConst(0)), [new Return(item)], []) };
        var shifted = new Binary(BinaryOp.Subtract, index, new IntConst(1));
        if (ap.Inner != null)
        {
            c.ValueOverride = shifted;
            try { statements.AddRange(Ladders.ElementAt(c, ap.Inner, orDefault).Item1.Body); }
            finally { c.ValueOverride = null; }
            return (new Folded([.. statements], element), "AppendPrepend1Iterator.TryGetElementAt: the value at index 0, else the iterator it wraps at one less");
        }
        var list = Interface(c, "IList", statements);
        statements.Add(new If(new Binary(BinaryOp.UnsignedLess, shifted, Count(list)), [new Return(new ReadAt(new LocalRef(list), shifted, SourceKind.List))], []));
        statements.Add(orDefault ? new Return(new DefaultOf(element)) : new Throw(ThrowKind.ArgumentOutOfRange, "index"));
        return (new Folded([.. statements], element), "AppendPrepend1Iterator.TryGetElementAt: the value at index 0, else the list at one less");
    }

    private static (Folded, string) Contains(AnswerContext c, IterNode ap)
    {
        // The values are tested with the default equality before the sequence: the one value of an AppendPrepend1Iterator, or for an AppendPrependN the appended values newest first, then the prepended ones newest first.
        var element = AnswerContext.T(ap.Output);
        var statements = new List<Stmt>();
        foreach (var slot in ap.Appended.Reverse().Concat(ap.Prepended))
            statements.Add(new If(new EqDefault(element, c.OperatorValue(slot), c.ValueRef), [new Return(new BoolConst(true))], []));
        if (ap.Inner != null) statements.AddRange(Ladders.Contains(c, ap.Inner).Item1.Body);
        else
        {
            var collection = Interface(c, "ICollection", statements);
            statements.Add(new Return(new CollectionContains(new LocalRef(collection), c.ValueRef)));
        }
        return (new Folded([.. statements], AnswerContext.Bool), "AppendPrepend.Contains: its values, then the sequence it wraps");
    }

    private static ImmutableArray<Stmt> Rewrite(IEnumerable<Stmt> body, Func<Stmt, Stmt> change) => [.. body.Select(s => Rewrite(s, change))];

    private static Stmt Rewrite(Stmt statement, Func<Stmt, Stmt> change) => change(statement switch
    {
        If branch => branch with { Then = Rewrite(branch.Then, change), Else = Rewrite(branch.Else, change) },
        EnumerateLoop loop => loop with { Body = Rewrite(loop.Body, change) },
        WhileLoop loop => loop with { Body = Rewrite(loop.Body, change) },
        TryFinally guarded => guarded with { Body = Rewrite(guarded.Body, change), Finally = Rewrite(guarded.Finally, change) },
        _ => statement,
    });
}
