// DefaultIfEmpty.cs and DefaultIfEmpty.SpeedOpt.cs, v10.0.0 (MIT, (c) .NET Foundation and Contributors; see THIRD-PARTY-NOTICES.md): what a DefaultIfEmptyIterator answers itself (ToArray, ToList, GetCount, TryGetFirst, TryGetLast, TryGetElementAt, Contains),
// written as the BCL writes them: it asks the sequence it wraps (`_source.ToArray()`, `_source.Count()`, `_source.TryGetFirst(out found)`, ...) and adds its default value where that answers nothing. A Select over it (Select.SpeedOpt.cs, IteratorSelectIterator)
// hands GetCount(true), TryGetFirst, TryGetLast and TryGetElementAt to it and selects what it finds.
using System.Collections.Immutable;
using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Core.Rules;

internal static class DefaultIfEmptyAnswers
{
    internal static bool Answers(Terminal terminal) => terminal is CountT { Predicate: null, Long: false } or AnyT { Predicate: null } or FirstT { Predicate: null } or LastT { Predicate: null } or ElementAtT or ContainsT or ToArrayT or ToListT or ToDictionaryT;

    internal static (Folded, string) Compile(AnswerContext c, IterNode d) => c.Plan.Terminal switch
    {
        CountT => Count(c, d),
        AnyT => Any(c, d),
        FirstT t => First(c, d, t.OrDefault),
        LastT t => Last(c, d, t.OrDefault),
        ElementAtT t => ElementAt(c, d, t.OrDefault),
        ContainsT => Contains(c, d),
        ToArrayT => ToArray(c, d),
        ToListT => ToList(c, d),
        ToDictionaryT t => ToDictionary(c, d, t),
        _ => throw new RuleStop(null, "the terminal is not registered"),
    };

    private static IterNode Under(IterNode top) => top.IsDefaultIfEmpty ? top : top.Inner!;

    private static Expr Default(AnswerContext c, IterNode d) => Streams.DefaultValue(c, d);

    // The sequence the iterator wraps is asked through the interfaces its static type fixes (a collection, a list); a source whose class the static type does not tell is asked by whether it is a private iterator, which generated code cannot see.
    private static void CheckRaw(AnswerContext c, IterNode d)
    {
        if (d.Inner != null) return;
        if (c.Plan.Source is ArraySource or ListSource or UserSealedIListSource or UserSealedCollectionSource
            or OpaqueSource { IsList: true }) return;
        throw new RuleStop(new Reason(new BclRef("DefaultIfEmpty.SpeedOpt.cs", "DefaultIfEmptyIterator"), "the iterator asks the sequence it wraps for its count, its first item or its copy, which it answers in a way that depends on the run-time class of a source whose static type does not tell it"), null);
    }

    // GetCount(onlyIfCheap: true) of the iterator: that of the sequence it wraps, a count of zero being one (the default item). A collection by its static type is asked for its Count, the iterators of the chain for theirs.
    internal static Cheapness CheapOf(AnswerContext c, IterNode d, LocalVar? collection)
    {
        var wrapped = Wrapped(c, d, collection);
        return wrapped.Count == null ? wrapped : wrapped with { Count = Zero(c, wrapped.Count) };
    }

    // GetCount(true) of what the iterator wraps: the one that the BCL asks (`_source.Count()` for a collection, GetCount(true) of an iterator).
    private static Cheapness Wrapped(AnswerContext c, IterNode d, LocalVar? collection) => d.Inner == null ? AppendPrependAnswers.Raw(c, collection) : AppendPrependAnswers.Wrapped(c, d.Inner, collection);

    // The statements of a body that return a value, with each of them changed into the statements that follow from it.
    private static ImmutableArray<Stmt> RewriteMany(IEnumerable<Stmt> body, Func<Stmt, IEnumerable<Stmt>> change) => [.. body.SelectMany(s => RewriteMany(s, change))];

    private static IEnumerable<Stmt> RewriteMany(Stmt statement, Func<Stmt, IEnumerable<Stmt>> change) => change(statement switch
    {
        If branch => branch with { Then = RewriteMany(branch.Then, change), Else = RewriteMany(branch.Else, change) },
        EnumerateLoop loop => loop with { Body = RewriteMany(loop.Body, change) },
        WhileLoop loop => loop with { Body = RewriteMany(loop.Body, change) },
        TryFinally guarded => guarded with { Body = RewriteMany(guarded.Body, change), Finally = RewriteMany(guarded.Finally, change) },
        _ => statement,
    });

    private static Expr Zero(AnswerContext c, Expr count) => new OneForNone(count, c.Builder.NewLocal("counted", AnswerContext.Int));

    // `count == 0 ? 1 : count` of what `_source.Count()` gives (GetCount of the iterator).
    private static (Folded, string) Count(AnswerContext c, IterNode d)
    {
        CheckRaw(c, d);
        const string rung = "DefaultIfEmpty.GetCount(onlyIfCheap: false): the count of what it wraps, one for none";
        if (d.Inner != null)
            return (new Folded(RewriteMany(Ladders.Count(c, d.Inner).Item1.Body, s => s is Return { Value: { } value } ? Counted(c, value) : [s]), AnswerContext.Int), rung);
        var statements = new List<Stmt>();
        var collection = AppendPrependAnswers.Interface(c, "ICollection", statements);
        statements.AddRange(Counted(c, AppendPrependAnswers.Count(collection)));
        return (new Folded([.. statements], AnswerContext.Int), rung);
    }

    private static IEnumerable<Stmt> Counted(AnswerContext c, Expr value)
    {
        var count = c.Builder.NewLocal("count", AnswerContext.Int);
        return [c.Builder.DeclareLocal(count, value), new Return(Zero(c, new LocalRef(count)))];
    }

    // AnyAll.cs: GetCount(onlyIfCheap: true) first (the count of what it wraps, never zero), then TryGetFirst, which for this iterator always finds an item: the stream of the iterator gives it (a select over it selects it).
    internal static (Folded, string) Any(AnswerContext c, IterNode top)
    {
        var d = Under(top);
        CheckRaw(c, d);
        var statements = new List<Stmt>();
        var collection = AppendPrependAnswers.CollectionOf(c, d, statements);
        var cheap = CheapOf(c, d, collection);
        if (cheap.Never) return (Streams.Fold(c, top, ListAccess.Enumerator, new ConsumeAny()), "AnyAll.cs: GetCount(onlyIfCheap: true) is -1, then TryGetFirst");
        var answer = new Return(new Binary(BinaryOp.NotEqual, cheap.Count!, new IntConst(0)));
        if (cheap.Always) return (new Folded([.. statements, answer], AnswerContext.Bool), "DefaultIfEmpty.GetCount(onlyIfCheap: true): the cheap count of what it wraps, one for none");
        statements.Add(new If(cheap.Test!, [answer], []));
        statements.AddRange(Streams.Fold(c, top, ListAccess.Enumerator, new ConsumeAny()).Body);
        return (new Folded([.. statements], AnswerContext.Bool), "DefaultIfEmpty.GetCount(onlyIfCheap: true) when it is cheap, else TryGetFirst");
    }

    internal static (Folded, string) First(AnswerContext c, IterNode top, bool orDefault)
    {
        var d = Under(top);
        CheckRaw(c, d);
        var element = AnswerContext.T(top.Output);
        var none = Default(c, d);
        if (d.Inner != null) return (new Folded(AppendPrependAnswers.Found(Ladders.First(c, d.Inner, false).Item1.Body, top, none), element), "DefaultIfEmpty.TryGetFirst: what the sequence gives first, else the default item");
        var statements = new List<Stmt>();
        if (AppendPrependAnswers.Unlisted(c, d))
            return (Streams.Fold(c, top, ListAccess.Enumerator, new ConsumeFirst(orDefault)),
                "DefaultIfEmpty.TryGetFirst: the enumerator, else the default item");
        var list = AppendPrependAnswers.Interface(c, "IList", statements);
        statements.Add(new If(new Binary(BinaryOp.Greater, AppendPrependAnswers.Count(list), new IntConst(0)), [new Return(Mapped(top, new ReadAt(new LocalRef(list), new IntConst(0), SourceKind.List)))], []));
        statements.Add(new Return(Mapped(top, none)));
        return (new Folded([.. statements], element), "DefaultIfEmpty.TryGetFirst: the first item of the list, else the default item");
    }

    private static Expr Mapped(IterNode top, Expr value) => top.IsDefaultIfEmpty ? value : AnswerContext.Select(top.Selectors, value);

    internal static (Folded, string) Last(AnswerContext c, IterNode top, bool orDefault)
    {
        var d = Under(top);
        CheckRaw(c, d);
        var element = AnswerContext.T(top.Output);
        var none = Default(c, d);
        if (d.Inner != null) return (new Folded(AppendPrependAnswers.Found(Ladders.Last(c, d.Inner, false).Item1.Body, top, none), element), "DefaultIfEmpty.TryGetLast: the last item the sequence gives, else the default item");
        var statements = new List<Stmt>();
        if (AppendPrependAnswers.Unlisted(c, d))
        {
            Consumer last = top.IsDefaultIfEmpty ? new ConsumeLast(orDefault)
                : new ConsumeLast(orDefault, ThrowKind.NoElements, AnswerContext.Ids(top.Selectors), element);
            return (Streams.Fold(c, top, ListAccess.Enumerator, last, selectors: top.IsDefaultIfEmpty),
                "DefaultIfEmpty.TryGetLast: the enumerator, else the default item");
        }
        var list = AppendPrependAnswers.Interface(c, "IList", statements);
        var count = c.Builder.NewLocal("count", AnswerContext.Int);
        statements.Add(c.Builder.DeclareLocal(count, AppendPrependAnswers.Count(list)));
        statements.Add(new If(new Binary(BinaryOp.Greater, new LocalRef(count), new IntConst(0)), [new Return(Mapped(top, new ReadAt(new LocalRef(list), new Binary(BinaryOp.Subtract, new LocalRef(count), new IntConst(1)), SourceKind.List)))], []));
        statements.Add(new Return(Mapped(top, none)));
        return (new Folded([.. statements], element), "DefaultIfEmpty.TryGetLast: the last item of the list, else the default item");
    }

    // TryGetElementAt: the item the sequence has at the index, else the default item for index 0, else nothing (the exception, or the default of the type).
    internal static (Folded, string) ElementAt(AnswerContext c, IterNode top, bool orDefault)
    {
        var d = Under(top);
        CheckRaw(c, d);
        var element = AnswerContext.T(top.Output);
        var none = Mapped(top, Default(c, d));
        var index = c.ValueRef;
        Stmt[] AtZero() => [new If(new Binary(BinaryOp.Equal, index, new IntConst(0)), [new Return(none)], [])];
        if (d.Inner != null)
        {
            // What the sequence does not have at the index: the default item for index 0, else nothing (the exception, or the default of the type).
            var body = RewriteMany(AppendPrependAnswers.Found(Ladders.ElementAt(c, d.Inner, false).Item1.Body, top), s => s switch
            {
                Throw { Kind: ThrowKind.ArgumentOutOfRange } => [.. AtZero(), orDefault ? new Return(new DefaultOf(element)) : s],
                _ => [s],
            });
            return (new Folded(body, element), "DefaultIfEmpty.TryGetElementAt: the item the sequence has there, else the default item for index 0");
        }
        var statements = new List<Stmt>();
        if (AppendPrependAnswers.Unlisted(c, d))
        {
            Consumer at = top.IsDefaultIfEmpty ? new ConsumeElementAt(c.ValueRef, orDefault)
                : new ConsumeElementAt(c.ValueRef, orDefault, AnswerContext.Ids(top.Selectors), element);
            return (Streams.Fold(c, top, ListAccess.Enumerator, at, selectors: top.IsDefaultIfEmpty),
                "DefaultIfEmpty.TryGetElementAt: the enumerator, else the default item for index 0");
        }
        var list = AppendPrependAnswers.Interface(c, "IList", statements);
        statements.Add(new If(new Binary(BinaryOp.UnsignedLess, index, AppendPrependAnswers.Count(list)), [new Return(Mapped(top, new ReadAt(new LocalRef(list), index, SourceKind.List)))], []));
        statements.AddRange(AtZero());
        statements.Add(orDefault ? new Return(new DefaultOf(element)) : new Throw(ThrowKind.ArgumentOutOfRange, "index"));
        return (new Folded([.. statements], element), "DefaultIfEmpty.TryGetElementAt: the list at the index, else the default item for index 0");
    }

    // Contains: a sequence with a cheap count is asked for it and then for Contains when it has items (the default item is tested when it has none); any other is enumerated, and a first MoveNext that finds nothing tests the default item.
    internal static (Folded, string) Contains(AnswerContext c, IterNode d)
    {
        CheckRaw(c, d);
        var element = AnswerContext.T(d.Output);
        var none = new EqDefault(element, c.ValueRef, Default(c, d));
        var statements = new List<Stmt>();
        var collection = AppendPrependAnswers.CollectionOf(c, d, statements);
        var inner = d.Inner;
        var cheap = Wrapped(c, d, collection);
        if (inner == null)
        {
            var count = c.Builder.NewLocal("count", AnswerContext.Int);
            statements.Add(c.Builder.DeclareLocal(count, AppendPrependAnswers.Count(collection!)));
            statements.Add(new If(new Binary(BinaryOp.Greater, new LocalRef(count), new IntConst(0)), [new Return(new CollectionContains(new LocalRef(collection!), c.ValueRef))], [new Return(none)]));
            return (new Folded([.. statements], AnswerContext.Bool), "DefaultIfEmpty.Contains: the Contains of what it wraps when it has items, else the default item");
        }
        var (producer, prologue) = Streams.Of(c, inner, ListAccess.Enumerator);
        var scan = new List<Stmt>(prologue);
        scan.AddRange(ProducerFold.Fold(c.Builder, producer, new ConsumeContains(c.ValueRef, Default(c, d))).Body);
        // An array with no item that a Where or a Select was made over is the empty array itself, whose count is cheap and zero: the default item is tested without an item read, which is the scan of an empty array.
        if (cheap.Never || !cheap.Observable) return (new Folded([.. statements, .. scan], AnswerContext.Bool), "DefaultIfEmpty.Contains: the enumerator, the default item when it gives none");
        var counted = c.Builder.NewLocal("count", AnswerContext.Int);
        var contains = Ladders.Contains(c, inner).Item1.Body;
        var answered = new List<Stmt> { c.Builder.DeclareLocal(counted, cheap.Count!), new If(new Binary(BinaryOp.Greater, new LocalRef(counted), new IntConst(0)), [.. contains], [new Return(none)]) };
        if (cheap.Always) return (new Folded([.. statements, .. answered], AnswerContext.Bool), "DefaultIfEmpty.Contains: the Contains of what it wraps when it has a cheap count above zero, else the default item");
        statements.Add(new If(cheap.Test!, [.. answered], []));
        statements.AddRange(scan);
        return (new Folded([.. statements], AnswerContext.Bool), "DefaultIfEmpty.Contains: the Contains of what it wraps when it has a cheap count above zero, else the enumerator");
    }

    // ToArray: `_source.ToArray()`, and an array of no item is the array of the default item.
    internal static (Folded, string) ToArray(AnswerContext c, IterNode top)
    {
        var d = Under(top);
        CheckRaw(c, d);
        var element = AnswerContext.T(top.Output);
        var returns = AnswerContext.ArrayOf(top.Output);
        if (!top.IsDefaultIfEmpty) return SelectedToArray(c, top, d);
        IEnumerable<Stmt> WithDefault(Expr array)
        {
            var result = c.Builder.NewLocal("array", returns);
            var one = c.Builder.NewLocal("single", returns);
            return
            [
                c.Builder.DeclareLocal(result, array),
                new If(new Binary(BinaryOp.Equal, new ReadCount(new LocalRef(result), SourceKind.Array), new IntConst(0)),
                    [c.Builder.DeclareLocal(one, new NewArray(element, new IntConst(1))), new WriteAt(new LocalRef(one), new IntConst(0), Mapped(top, Default(c, d)), SourceKind.Array), new Return(new LocalRef(one))], []),
                new Return(new LocalRef(result)),
            ];
        }
        if (d.Inner != null)
        {
            var inner = Ladders.ToArrayOf(c, d.Inner).Item1.Body;
            return (new Folded(RewriteMany(inner, s => s is Return { Value: { } value } ? WithDefault(value) : [s]), returns), "DefaultIfEmpty.ToArray: the array of what it wraps, or the default item");
        }
        // Enumerable.ToArray of a collection: nothing for a count of zero, else an array of the count filled by CopyTo.
        var statements = new List<Stmt>();
        var collection = AppendPrependAnswers.Interface(c, "ICollection", statements);
        var count = c.Builder.NewLocal("count", AnswerContext.Int);
        var copy = c.Builder.NewLocal("copy", returns);
        statements.Add(c.Builder.DeclareLocal(count, AppendPrependAnswers.Count(collection)));
        statements.Add(new If(new Binary(BinaryOp.NotEqual, new LocalRef(count), new IntConst(0)),
            [c.Builder.DeclareLocal(copy, new NewArray(element, new LocalRef(count))), new CopyToArray(new LocalRef(collection), new LocalRef(copy), new IntConst(0)), new Return(new LocalRef(copy))], []));
        statements.AddRange(WithDefault(new EmptyArrayOf(element)));
        return (new Folded([.. statements], returns), "DefaultIfEmpty.ToArray: the copy of what it wraps, or the default item");
    }

    // IteratorSelectIterator.ToArray over the iterator: its cheap count (never zero) sizes the array and the items are selected into it, else a growth buffer.
    private static (Folded, string) SelectedToArray(AnswerContext c, IterNode top, IterNode d)
    {
        Folded Lazy() => Streams.Fold(c, top, ListAccess.Enumerator, new ConsumeToArray());
        var returns = AnswerContext.ArrayOf(top.Output);
        var statements = new List<Stmt>();
        var collection = AppendPrependAnswers.CollectionOf(c, d, statements);
        var cheap = CheapOf(c, d, collection);
        if (cheap.Never || !cheap.Observable) return (Lazy(), "IteratorSelectIterator.ToArrayNoPresizing: a growth buffer over the iterator");
        var exact = AppendPrependAnswers.SelectedArray(c, top, cheap);
        if (cheap.Always) return (new Folded([.. statements, .. exact], returns), "IteratorSelectIterator.ToArray: an array of the cheap count, each selected item written into its place");
        statements.Add(new If(cheap.Test!, [.. exact], []));
        statements.AddRange(Lazy().Body);
        return (new Folded([.. statements], returns), "IteratorSelectIterator.ToArray: an array of the cheap count for a collection, else a growth buffer");
    }

    // ToList: `_source.ToList()` (a List constructed over a collection, the list of the iterator it wraps), and a list of no item gets the default item added.
    internal static (Folded, string) ToList(AnswerContext c, IterNode top)
    {
        var d = Under(top);
        CheckRaw(c, d);
        var returns = AnswerContext.ListOf(top.Output);
        if (!top.IsDefaultIfEmpty)
        {
            var statements = new List<Stmt>();
            var collection = AppendPrependAnswers.CollectionOf(c, d, statements);
            return AppendPrependAnswers.SelectedList(c, top, CheapOf(c, d, collection), statements);
        }
        IEnumerable<Stmt> WithDefault(Expr list)
        {
            var result = c.Builder.NewLocal("list", returns);
            return
            [
                c.Builder.DeclareLocal(result, list),
                new If(new Binary(BinaryOp.Equal, new ReadCount(new LocalRef(result), SourceKind.List), new IntConst(0)), [new ListAdd(result, Mapped(top, Default(c, d)))], []),
                new Return(new LocalRef(result)),
            ];
        }
        if (d.Inner != null) return (new Folded(RewriteMany(Ladders.ToListOf(c, d.Inner).Item1.Body, s => s is Return { Value: { } value } ? WithDefault(value) : [s]), returns), "DefaultIfEmpty.ToList: the list of what it wraps, with the default item added to an empty one");
        return (new Folded([.. WithDefault(new NewListOf(AnswerContext.T(d.Input), c.SourceRef))], returns), "DefaultIfEmpty.ToList: a list over what it wraps, with the default item added to an empty one");
    }

    // ToDictionary reads the cheap count of the iterator (TryGetNonEnumeratedCount: GetCount(true)), which is the count of what it wraps, one for none.
    internal static (Folded, string) ToDictionary(AnswerContext c, IterNode top, ToDictionaryT t)
    {
        var d = Under(top);
        CheckRaw(c, d);
        var statements = new List<Stmt>();
        var collection = AppendPrependAnswers.CollectionOf(c, d, statements);
        var cheap = CheapOf(c, d, collection);
        var folded = Streams.Fold(c, top, ListAccess.Enumerator, Ladders.DictionaryConsumer(c, t, cheap.Never ? null : AppendPrependAnswers.CountOrAbsent(cheap), cheap.Test != null));
        return (new Folded([.. statements, .. folded.Body], folded.Returns), "ToDictionary: " + (cheap.Never ? "no cheap count, the enumerator of the iterator" : "the cheap count of the iterator, then the enumerator"));
    }
}
