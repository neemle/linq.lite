// AppendPrepend.cs and AppendPrepend.SpeedOpt.cs, v10.0.0 (MIT, (c) .NET Foundation and Contributors; see THIRD-PARTY-NOTICES.md): what an AppendPrepend1Iterator and an AppendPrependN answer themselves (GetCount, ToArray, ToList, TryGetFirst, TryGetLast,
// TryGetElementAt, Contains), written as the BCL writes them: the count of the sequence they wrap plus their values, a first or a last item that the wrapped sequence is asked for only when the value does not answer, the values tested before the sequence,
// an array or a list of the cheap count. Select.SpeedOpt.cs, IteratorSelectIterator: a Select over such an iterator hands GetCount(true), TryGetFirst, TryGetLast and TryGetElementAt to it and selects what it finds.
using System.Collections.Immutable;
using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Core.Rules;

internal static class AppendPrependAnswers
{
    internal static bool Answers(Terminal terminal) => terminal is CountT { Predicate: null, Long: false } or AnyT { Predicate: null } or FirstT { Predicate: null } or LastT { Predicate: null } or ElementAtT or ContainsT or ToArrayT or ToListT or ToDictionaryT;

    internal static (Folded, string) Compile(AnswerContext c, IterNode ap) => c.Plan.Terminal switch
    {
        CountT => Count(c, ap),
        AnyT => Any(c, ap),
        FirstT t => First(c, ap, t.OrDefault),
        LastT t => Last(c, ap, t.OrDefault),
        ElementAtT t => ElementAt(c, ap, t.OrDefault),
        ContainsT => Contains(c, ap),
        ToArrayT => ToArray(c, ap),
        ToListT => ToList(c, ap),
        ToDictionaryT t => ToDictionary(c, ap, t),
        _ => throw new RuleStop(null, "the terminal is not registered"),
    };

    /// <summary>What an answer is asked of the iterator: the rules check each against the kind of sequence the iterator wraps.</summary>
    private enum Ask { Count, Any, First, Last, ElementAt, Contains, ToArray, ToList, ToDictionary }

    // A wrapped source that is a collection by its static type is asked through its interfaces, which the static type fixes; any other is asked by its run-time class, of which only the answers that a test of a public interface decides are written: the copy of
    // a collection (ToArray, ToList, Contains), and the count of one that is an ICollection<T> by its static type. The rest depend on whether the object is a private iterator of System.Linq, which generated code cannot ask.
    private static void CheckRaw(AnswerContext c, IterNode ap, Ask ask)
    {
        if (ap.Inner != null) return;
        var source = c.Plan.Source;
        if (source is ArraySource or ListSource or UserSealedIListSource or UserSealedCollectionSource
            or OpaqueSource { IsList: true }) return;
        if (ask is Ask.ToArray or Ask.ToList or Ask.Contains) return;
        if (source.IsCollection && ask is Ask.Count or Ask.Any) return;
        throw new RuleStop(new Reason(new BclRef("AppendPrepend.SpeedOpt.cs", Member(ap)), "the iterator asks the sequence it wraps for its count, its first item or its capacity, and which of those it can answer without enumerating depends on the run-time class of a source whose static type does not tell it"), null);
    }

    internal static bool Unlisted(AnswerContext c, IterNode ap) =>
        ap.Inner == null && c.Plan.Source is UserSealedCollectionSource;

    internal static string Member(IterNode ap) => ap.Class == BclClass.AppendPrepend1Iterator ? "AppendPrepend1Iterator" : "AppendPrependN";

    // The iterator an answer is about: the node itself, or the AppendPrepend that a Select over it hands the questions to. The select applies its selectors to what the iterator finds.
    private static IterNode Under(IterNode top) => top.IsAppendPrepend ? top : top.Inner!;

    private static Expr Mapped(IterNode top, Expr value) => top.IsAppendPrepend ? value : AnswerContext.Select(top.Selectors, value);

    private static int Values(IterNode ap) => ap.Prepended.Length + ap.Appended.Length;

    private static bool Appending1(IterNode ap) => ap.Class == BclClass.AppendPrepend1Iterator && ap.Appended.Length == 1;

    private static bool Prepending1(IterNode ap) => ap.Class == BclClass.AppendPrepend1Iterator && ap.Prepended.Length == 1;

    private static TypeRef Of(AnswerContext c, string name) => new($"global::System.Collections.Generic.{name}<{c.Plan.Source.Element.Display}>");

    internal static LocalVar Interface(AnswerContext c, string name, List<Stmt> statements)
    {
        var local = c.Builder.NewLocal(name == "ICollection" ? "collection" : "list", Of(c, name));
        statements.Add(c.Builder.DeclareLocal(local, new AsType(c.SourceRef, local.Type)));
        return local;
    }

    internal static Expr Count(LocalVar collection) => new ReadCount(new LocalRef(collection), SourceKind.List);

    internal static Expr Plus(Expr count, int values) => new Binary(BinaryOp.Add, count, new IntConst(values));

    // The answers an iterator that wraps a select over another AppendPrepend gives are the ones of that other iterator: a found value is selected, a missing one is not.
    internal static ImmutableArray<Stmt> Found(IEnumerable<Stmt> body, IterNode top, Expr? whenNone = null) =>
        Rewrite(body, s => s switch
        {
            Throw { Kind: ThrowKind.NoElements } when whenNone != null => new Return(Mapped(top, whenNone)),
            Return { Value: DefaultOf } => new Return(new DefaultOf(AnswerContext.T(top.Output))),
            Return { Value: { } value } => new Return(Mapped(top, value)),
            _ => s,
        });

    // `_source.Count() + n`: the iterator it wraps gives GetCount(false), any other sequence its Count (the interface member of a collection).
    internal static (Folded, string) Count(AnswerContext c, IterNode ap)
    {
        CheckRaw(c, ap, Ask.Count);
        const string rung = "AppendPrepend.GetCount(onlyIfCheap: false): the count of what it wraps plus its values";
        if (ap.Inner != null) return (new Folded(Rewrite(Ladders.Count(c, ap.Inner).Item1.Body, s => s is Return { Value: { } value } ? new Return(Plus(value, Values(ap))) : s), AnswerContext.Int), rung);
        var statements = new List<Stmt>();
        var collection = Interface(c, "ICollection", statements);
        statements.Add(new Return(Plus(Count(collection), Values(ap))));
        return (new Folded([.. statements], AnswerContext.Int), rung);
    }

    // AnyAll.cs: GetCount(onlyIfCheap: true) first (a collection or a select over an indexed source has a cheap count), then TryGetFirst, which for these iterators finds an item (a select over the iterator selects it).
    internal static (Folded, string) Any(AnswerContext c, IterNode top)
    {
        var ap = Under(top);
        CheckRaw(c, ap, Ask.Any);
        var statements = new List<Stmt>();
        var collection = CollectionOf(c, ap, statements);
        var cheap = CheapOf(c, ap, collection);
        if (cheap.Never) return (Streams.Fold(c, top, ListAccess.Enumerator, new ConsumeAny()), "AnyAll.cs: GetCount(onlyIfCheap: true) is -1, then TryGetFirst");
        var answer = new Return(new Binary(BinaryOp.NotEqual, cheap.Count!, new IntConst(0)));
        if (cheap.Always) return (new Folded([.. statements, answer], AnswerContext.Bool), "AppendPrepend.GetCount(onlyIfCheap: true): the cheap count of what it wraps plus its values");
        // An array with no item that a Where or a Select was made over is the empty array itself, whose count is cheap: no item is read and no selector over the iterator runs.
        statements.Add(new If(cheap.Test!, [answer], []));
        statements.AddRange(Streams.Fold(c, top, ListAccess.Enumerator, new ConsumeAny()).Body);
        return (new Folded([.. statements], AnswerContext.Bool), "AppendPrepend.GetCount(onlyIfCheap: true) when it is cheap, else TryGetFirst");
    }

    internal static (Folded, string) First(AnswerContext c, IterNode top, bool orDefault)
    {
        var ap = Under(top);
        CheckRaw(c, ap, Ask.First);
        var element = AnswerContext.T(top.Output);
        // AppendPrepend1Iterator.TryGetFirst: a prepended value is the first item without asking the sequence; an appended value only after the sequence has none, and the sequence is asked as the BCL asks it: a list through its count and its
        // first item, an iterator by its own TryGetFirst.
        if (Appending1(ap) && !Unlisted(c, ap))
            return (new Folded(FirstOfWrapped(c, top), element),
                "AppendPrepend1Iterator.TryGetFirst: what the sequence gives first, else the appended value");
        if (Prepending1(ap)) return (new Folded([new Return(Mapped(top, c.OperatorValue(ap.Prepended[0])))], element), "AppendPrepend1Iterator.TryGetFirst: the prepended value");
        return (Streams.Fold(c, top, ListAccess.Enumerator, new ConsumeFirst(orDefault)), "Iterator.TryGetFirst: the enumerator");
    }

    // `first = _source.TryGetFirst(out found); if (found) return first; return item;` for an AppendPrepend1Iterator that appends.
    private static ImmutableArray<Stmt> FirstOfWrapped(AnswerContext c, IterNode top)
    {
        var ap = Under(top);
        var item = c.OperatorValue(ap.Appended[0]);
        if (ap.Inner != null) return Found(Ladders.First(c, ap.Inner, false).Item1.Body, top, item);
        var statements = new List<Stmt>();
        var list = Interface(c, "IList", statements);
        statements.Add(new If(new Binary(BinaryOp.Greater, Count(list), new IntConst(0)), [new Return(Mapped(top, new ReadAt(new LocalRef(list), new IntConst(0), SourceKind.List)))], []));
        statements.Add(new Return(Mapped(top, item)));
        return [.. statements];
    }

    internal static (Folded, string) Last(AnswerContext c, IterNode top, bool orDefault)
    {
        var ap = Under(top);
        CheckRaw(c, ap, Ask.Last);
        var element = AnswerContext.T(top.Output);
        if (Appending1(ap)) return (new Folded([new Return(Mapped(top, c.OperatorValue(ap.Appended[0])))], element), "AppendPrepend1Iterator.TryGetLast: the appended value");
        if (!Prepending1(ap) || Unlisted(c, ap))
            return (Streams.Fold(c, top, ListAccess.Enumerator, top.IsAppendPrepend ? new ConsumeLast(orDefault) : new ConsumeLast(orDefault, ThrowKind.NoElements, AnswerContext.Ids(top.Selectors), element), selectors: top.IsAppendPrepend),
            "Iterator.TryGetLast: the enumerator");
        // A prepended value: the last item of the sequence it wraps, the value when that has none.
        var item = c.OperatorValue(ap.Prepended[0]);
        if (ap.Inner != null) return (new Folded(Found(Ladders.Last(c, ap.Inner, false).Item1.Body, top, item), element), "AppendPrepend1Iterator.TryGetLast: the last item of the iterator it wraps, else the prepended value");
        var statements = new List<Stmt>();
        var list = Interface(c, "IList", statements);
        var count = c.Builder.NewLocal("count", AnswerContext.Int);
        statements.Add(c.Builder.DeclareLocal(count, Count(list)));
        statements.Add(new If(new Binary(BinaryOp.Greater, new LocalRef(count), new IntConst(0)), [new Return(Mapped(top, new ReadAt(new LocalRef(list), new Binary(BinaryOp.Subtract, new LocalRef(count), new IntConst(1)), SourceKind.List)))], []));
        statements.Add(new Return(Mapped(top, item)));
        return (new Folded([.. statements], element), "AppendPrepend1Iterator.TryGetLast: the last item of the list, else the prepended value");
    }

    internal static (Folded, string) ElementAt(AnswerContext c, IterNode top, bool orDefault)
    {
        var ap = Under(top);
        CheckRaw(c, ap, Ask.ElementAt);
        var element = AnswerContext.T(top.Output);
        Consumer Stream() => top.IsAppendPrepend ? new ConsumeElementAt(c.ValueRef, orDefault) : new ConsumeElementAt(c.ValueRef, orDefault, AnswerContext.Ids(top.Selectors), element);
        if (Appending1(ap) && !Unlisted(c, ap))
        {
            // Iterator.TryGetElementAt: index 0 is TryGetFirst (which this iterator overrides), any other index is read by enumerating.
            var stream = Streams.Fold(c, top, ListAccess.Enumerator, Stream(), selectors: top.IsAppendPrepend);
            return (new Folded([new If(new Binary(BinaryOp.Equal, c.ValueRef, new IntConst(0)), [.. FirstOfWrapped(c, top)], []), .. stream.Body], element), "AppendPrepend1Iterator.TryGetFirst for index 0, else the enumerator");
        }
        if (!Prepending1(ap) || Unlisted(c, ap))
            return (Streams.Fold(c, top, ListAccess.Enumerator, Stream(), selectors: top.IsAppendPrepend),
                "Iterator.TryGetElementAt: the enumerator");
        // AppendPrepend1Iterator.TryGetElementAt for a prepended value: index 0 is the value, any other index is asked of the sequence it wraps, one less.
        var index = c.ValueRef;
        var item = c.OperatorValue(ap.Prepended[0]);
        var statements = new List<Stmt> { new If(new Binary(BinaryOp.Equal, index, new IntConst(0)), [new Return(Mapped(top, item))], []) };
        var shifted = new Binary(BinaryOp.Subtract, index, new IntConst(1));
        if (ap.Inner != null)
        {
            c.ValueOverride = shifted;
            try { statements.AddRange(Found(Ladders.ElementAt(c, ap.Inner, orDefault).Item1.Body, top)); }
            finally { c.ValueOverride = null; }
            return (new Folded([.. statements], element), "AppendPrepend1Iterator.TryGetElementAt: the value at index 0, else the iterator it wraps at one less");
        }
        var list = Interface(c, "IList", statements);
        statements.Add(new If(new Binary(BinaryOp.UnsignedLess, shifted, Count(list)), [new Return(Mapped(top, new ReadAt(new LocalRef(list), shifted, SourceKind.List)))], []));
        statements.Add(orDefault ? new Return(new DefaultOf(element)) : new Throw(ThrowKind.ArgumentOutOfRange, "index"));
        return (new Folded([.. statements], element), "AppendPrepend1Iterator.TryGetElementAt: the value at index 0, else the list at one less");
    }

    internal static (Folded, string) Contains(AnswerContext c, IterNode ap)
    {
        CheckRaw(c, ap, Ask.Contains);
        // The values are tested with the default equality before the sequence: the one value of an AppendPrepend1Iterator, or for an AppendPrependN the appended values newest first, then the prepended ones newest first.
        var element = AnswerContext.T(ap.Output);
        var statements = new List<Stmt>();
        foreach (var slot in ap.Appended.Reverse().Concat(ap.Prepended))
            statements.Add(new If(new EqDefault(element, c.OperatorValue(slot), c.ValueRef), [new Return(new BoolConst(true))], []));
        if (ap.Inner != null) statements.AddRange(Ladders.Contains(c, ap.Inner).Item1.Body);
        else
        {
            var collection = Interface(c, "ICollection", statements);
            if (c.Plan.Source.IsCollection) statements.Add(new Return(new CollectionContains(new LocalRef(collection), c.ValueRef)));
            else
            {
                // Contains.cs: a collection answers by its own Contains, any other sequence is enumerated and compared with the default equality.
                statements.Add(new If(new IsNull(new LocalRef(collection), Negated: true), [new Return(new CollectionContains(new LocalRef(collection), c.ValueRef))], []));
                statements.AddRange(ProducerFold.Fold(c.Builder, new Enumerate(c.SourceRef, SourceKind.Sequence, element), new ConsumeContains(c.ValueRef)).Body);
            }
        }
        return (new Folded([.. statements], AnswerContext.Bool), "AppendPrepend.Contains: its values, then the sequence it wraps");
    }

    // GetCount(onlyIfCheap: true) of the iterator: the count of what it wraps plus its values when that is cheap, -1 when it is not. <see cref="Count"/> is the count when <see cref="Test"/> holds (always when it is null), and a null
    // count means never. A collection by its static type and a select over an indexed source have a cheap count, the other iterator classes have none; a select over another AppendPrepend has the one of that iterator; a sequence whose class the static
    // type does not tell has one when it is an ICollection<T> (the test the rules can make) and perhaps when it is a private iterator (the one they cannot); and Where and Select over an array that has no item are the empty array itself (Where.cs,
    // Select.cs), which is a collection with a count of zero.
    internal static Cheapness CheapOf(AnswerContext c, IterNode ap, LocalVar? collection) =>
        (ap.Inner == null ? Raw(c, collection) : Wrapped(c, ap.Inner, collection)).Plus(Values(ap));

    internal static Cheapness Raw(AnswerContext c, LocalVar? collection) =>
        c.Plan.Source.IsCollection ? new(null, Count(collection!), true) : new(new IsNull(new LocalRef(collection!), Negated: true), Count(collection!), true);

    internal static Cheapness Wrapped(AnswerContext c, IterNode wrapped, LocalVar? collection)
    {
        if (wrapped.IsIndexedSelect) return new(null, IndexedAnswers.CountOf(c, wrapped), true);
        if (wrapped.IsSelectOverAppendPrepend) return CheapOf(c, wrapped.Inner!, collection);
        if (wrapped.IsAppendPrepend) return CheapOf(c, wrapped, collection);
        if (wrapped.IsDefaultIfEmpty) return DefaultIfEmptyAnswers.CheapOf(c, wrapped, collection);
        if (wrapped.IsSelectOverIterator) return DefaultIfEmptyAnswers.CheapOf(c, wrapped.Inner!, collection);
        if (c.Plan.Source is ArraySource && !HoldsAppendPrepend(wrapped)) return new(new Binary(BinaryOp.Equal, new ReadCount(c.SourceRef, SourceKind.Array), new IntConst(0)), new IntConst(0), false);
        return new(null, null, true);
    }

    internal static bool HoldsAppendPrepend(IterNode? node)
    {
        for (; node != null; node = node.Inner) if (node.IsAppendPrepend || node.IsDefaultIfEmpty) return true;
        return false;
    }

    // Whether the cheap count reads the source itself as a collection: the iterator wraps it, or wraps selects over iterators one of which does.
    internal static bool ReadsSource(IterNode ap)
    {
        for (var node = ap; node != null; node = node.Inner)
        {
            if ((node.IsAppendPrepend || node.IsDefaultIfEmpty) && node.Inner == null) return true;
            if (!node.IsAppendPrepend && !node.IsDefaultIfEmpty && !node.IsSelectOverIterator) return false;
        }
        return false;
    }

    // The declaration of the collection the raw source is asked as, which the cheap count of a wrapped source reads.
    internal static LocalVar? CollectionOf(AnswerContext c, IterNode ap, List<Stmt> statements) => ReadsSource(ap) ? Interface(c, "ICollection", statements) : null;

    internal static Expr CountOrAbsent(Cheapness cheap) => cheap.Test == null ? cheap.Count! : new Conditional(cheap.Test, cheap.Count!, new IntConst(-1));

    // ToArray of the iterator (AppendPrepend.SpeedOpt.cs, ToArray and LazyToArray): with a cheap count one array of the exact size, the prepended values first, the collection copied by CopyTo (the items of a select by its enumerator), the appended values last; without one
    // a growth buffer over the whole stream, whose result is the same array.
    internal static (Folded, string) ToArray(AnswerContext c, IterNode top)
    {
        var ap = Under(top);
        CheckRaw(c, ap, Ask.ToArray);
        Folded Lazy() => Streams.Fold(c, top, ListAccess.Enumerator, new ConsumeToArray());
        var statements = new List<Stmt>();
        var collection = CollectionOf(c, ap, statements);
        var cheap = CheapOf(c, ap, collection);
        // The empty array that Where and Select over an array make is not told from the iterator by an array that is filled from it: the array is the same.
        if (cheap.Never || !cheap.Observable) return (Lazy(), "AppendPrepend.LazyToArray: a growth buffer over the prepended values, the sequence and the appended values");
        var exact = top.IsAppendPrepend ? ExactArray(c, ap, collection) : SelectedArray(c, top, cheap);
        if (cheap.Always) return (new Folded([.. statements, .. exact], AnswerContext.ArrayOf(top.Output)), "AppendPrepend.ToArray: an array of the exact size, the values and the copy of what it wraps");
        statements.Add(new If(cheap.Test!, [.. exact], []));
        statements.AddRange(Lazy().Body);
        return (new Folded([.. statements], AnswerContext.ArrayOf(top.Output)), "AppendPrepend.ToArray: an array of the exact size for a collection, else LazyToArray");
    }

    // IteratorSelectIterator.ToArray with a cheap count of the iterator: an array of that size, each item of the iterator selected into its place.
    internal static List<Stmt> SelectedArray(AnswerContext c, IterNode top, Cheapness cheap)
    {
        var statements = new List<Stmt>();
        var count = c.Builder.NewLocal("count", AnswerContext.Int);
        var array = c.Builder.NewLocal("array", AnswerContext.ArrayOf(top.Output));
        var index = c.Builder.NewLocal("index", AnswerContext.Int);
        statements.Add(c.Builder.DeclareLocal(count, cheap.Count!));
        statements.Add(c.Builder.DeclareLocal(array, new NewArray(AnswerContext.T(top.Output), new LocalRef(count))));
        statements.Add(c.Builder.DeclareLocal(index, new IntConst(0)));
        statements.AddRange(Streams.Fold(c, top, ListAccess.Enumerator, new ConsumeFill(array, index)).Body);
        statements.Add(new Return(new LocalRef(array)));
        return statements;
    }

    private static List<Stmt> ExactArray(AnswerContext c, IterNode ap, LocalVar? collection)
    {
        var statements = new List<Stmt>();
        var count = c.Builder.NewLocal("count", AnswerContext.Int);
        var array = c.Builder.NewLocal("array", AnswerContext.ArrayOf(ap.Output));
        statements.Add(c.Builder.DeclareLocal(count, CheapOf(c, ap, collection).Count!));
        statements.Add(c.Builder.DeclareLocal(array, new NewArray(AnswerContext.T(ap.Output), new LocalRef(count))));
        for (var j = 0; j < ap.Prepended.Length; j++)
            statements.Add(new WriteAt(new LocalRef(array), new IntConst(j), c.OperatorValue(ap.Prepended[j]), SourceKind.Array));
        if (ap.Inner == null) statements.Add(new CopyToArray(new LocalRef(collection!), new LocalRef(array), new IntConst(ap.Prepended.Length)));
        else
        {
            var index = c.Builder.NewLocal("index", AnswerContext.Int);
            statements.Add(c.Builder.DeclareLocal(index, new IntConst(ap.Prepended.Length)));
            var (producer, prologue) = Streams.Of(c, ap.Inner, ListAccess.Enumerator);
            statements.AddRange(prologue);
            statements.AddRange(ProducerFold.Fold(c.Builder, producer, new ConsumeFill(array, index)).Body);
        }
        for (var k = 0; k < ap.Appended.Length; k++)
            statements.Add(new WriteAt(new LocalRef(array), new Binary(BinaryOp.Subtract, new ReadCount(new LocalRef(array), SourceKind.Array), new IntConst(ap.Appended.Length - k)), c.OperatorValue(ap.Appended[k]), SourceKind.Array));
        statements.Add(new Return(new LocalRef(array)));
        return statements;
    }

    // ToList of the iterator: the list is created with the cheap count (an empty one when there is none), the prepended values come first, then the wrapped sequence through AddRange (a collection by its count and CopyTo, anything else item by item), then the appended ones.
    // One value over a sequence that is empty is a list of that value and of capacity one, without enumerating. AppendPrependN writes its values through a span of a list whose count was set, which the capacity shows.
    internal static (Folded, string) ToList(AnswerContext c, IterNode top)
    {
        var ap = Under(top);
        CheckRaw(c, ap, Ask.ToList);
        var element = AnswerContext.T(ap.Output);
        var statements = new List<Stmt>();
        var collection = CollectionOf(c, ap, statements);
        var cheap = CheapOf(c, ap, collection);
        if (!top.IsAppendPrepend) return SelectedList(c, top, cheap, statements);
        var list = c.Builder.NewLocal("list", AnswerContext.ListOf(ap.Output));
        Expr created = new NewList(element, null);
        if (!cheap.Never)
        {
            var count = c.Builder.NewLocal("count", AnswerContext.Int);
            statements.Add(c.Builder.DeclareLocal(count, CountOrAbsent(cheap)));
            if (ap.Class == BclClass.AppendPrepend1Iterator)
            {
                var one = c.Builder.NewLocal("single", AnswerContext.ListOf(ap.Output));
                var item = c.OperatorValue((ap.Prepended.IsEmpty ? ap.Appended : ap.Prepended)[0]);
                statements.Add(new If(new Binary(BinaryOp.Equal, new LocalRef(count), new IntConst(1)), [c.Builder.DeclareLocal(one, new NewList(element, new IntConst(1))), new ListAdd(one, item), new Return(new LocalRef(one))], []));
            }
            Expr sized = new NewList(element, new LocalRef(count));
            created = cheap.Always ? sized : new Conditional(new Binary(BinaryOp.Equal, new LocalRef(count), new IntConst(-1)), created, sized);
        }
        statements.Add(c.Builder.DeclareLocal(list, created));
        var length = new ReadCount(new LocalRef(list), SourceKind.List);
        if (ap.Class == BclClass.AppendPrepend1Iterator)
        {
            if (!ap.Prepended.IsEmpty) statements.Add(new ListAdd(list, c.OperatorValue(ap.Prepended[0])));
            AddRange(c, ap, list, statements);
            if (!ap.Appended.IsEmpty) statements.Add(new ListAdd(list, c.OperatorValue(ap.Appended[0])));
        }
        else
        {
            if (!ap.Prepended.IsEmpty)
            {
                statements.Add(new ListSetCount(list, new IntConst(ap.Prepended.Length)));
                for (var j = 0; j < ap.Prepended.Length; j++) statements.Add(new ListWriteAt(list, new IntConst(j), c.OperatorValue(ap.Prepended[j])));
            }
            AddRange(c, ap, list, statements);
            if (!ap.Appended.IsEmpty)
            {
                statements.Add(new ListSetCount(list, new Binary(BinaryOp.Add, length, new IntConst(ap.Appended.Length))));
                for (var k = 0; k < ap.Appended.Length; k++)
                    statements.Add(new ListWriteAt(list, new Binary(BinaryOp.Subtract, length, new IntConst(ap.Appended.Length - k)), c.OperatorValue(ap.Appended[k])));
            }
        }
        statements.Add(new Return(new LocalRef(list)));
        return (new Folded([.. statements], AnswerContext.ListOf(ap.Output)), "AppendPrepend.ToList: a list of the cheap count, the values around AddRange of what it wraps");
    }

    // IteratorSelectIterator.ToList: the count of the iterator, a list of that capacity whose count is set and whose items are written by the selected items of the iterator; without a cheap count a growth buffer.
    internal static (Folded, string) SelectedList(AnswerContext c, IterNode top, Cheapness cheap, List<Stmt> statements)
    {
        Folded Lazy() => Streams.Fold(c, top, ListAccess.Enumerator, new ConsumeToList());
        var returns = AnswerContext.ListOf(top.Output);
        if (cheap.Never || !cheap.Observable) return (Lazy(), "IteratorSelectIterator.ToListNoPresizing: a growth buffer over the iterator");
        var exact = new List<Stmt>();
        var count = c.Builder.NewLocal("count", AnswerContext.Int);
        var list = c.Builder.NewLocal("list", returns);
        var index = c.Builder.NewLocal("index", AnswerContext.Int);
        exact.Add(c.Builder.DeclareLocal(count, cheap.Count!));
        exact.Add(c.Builder.DeclareLocal(list, new NewList(AnswerContext.T(top.Output), new LocalRef(count))));
        exact.Add(new ListSetCount(list, new LocalRef(count)));
        exact.Add(c.Builder.DeclareLocal(index, new IntConst(0)));
        exact.AddRange(Streams.Fold(c, top, ListAccess.Enumerator, new ConsumeFill(list, index, SourceKind.List)).Body);
        exact.Add(new Return(new LocalRef(list)));
        if (cheap.Always) return (new Folded([.. statements, .. exact], returns), "IteratorSelectIterator.ToList: a list of the cheap count, each selected item written into its place");
        statements.Add(new If(cheap.Test!, [.. exact], []));
        statements.AddRange(Lazy().Body);
        return (new Folded([.. statements], returns), "IteratorSelectIterator.ToList: a list of the cheap count for a collection, else a growth buffer");
    }

    // `list.AddRange(_source)`: the call on a sequence the plan holds, the loop of the Add of each item for a select or a where it wraps (an iterator is no collection, so AddRange enumerates it).
    private static void AddRange(AnswerContext c, IterNode ap, LocalVar list, List<Stmt> statements)
    {
        if (ap.Inner == null)
        {
            statements.Add(new ListAddRange(list, c.SourceRef, AnswerContext.T(ap.Input)));
            return;
        }
        var (producer, prologue) = Streams.Of(c, ap.Inner, ListAccess.Enumerator);
        statements.AddRange(prologue);
        statements.AddRange(ProducerFold.Fold(c.Builder, producer, new ConsumeAddTo(list)).Body);
    }

    // ToDictionary reads the cheap count of the iterator (TryGetNonEnumeratedCount: GetCount(true)) as the capacity of the dictionary and then adds the items of its enumerator. A select over the iterator has the count of the iterator.
    internal static (Folded, string) ToDictionary(AnswerContext c, IterNode top, ToDictionaryT t)
    {
        var ap = Under(top);
        CheckRaw(c, ap, Ask.ToDictionary);
        var statements = new List<Stmt>();
        var collection = CollectionOf(c, ap, statements);
        var cheap = CheapOf(c, ap, collection);
        if (cheap.Test != null && cheap.Observable)
            throw new RuleStop(new Reason(new BclRef("ToCollection.cs", "ToDictionary"), "the capacity of the dictionary is the cheap count of the sequence the iterator wraps, which for a sequence whose class the static type does not tell is that of its private iterator class"), null);
        var folded = Streams.Fold(c, top, ListAccess.Enumerator, Ladders.DictionaryConsumer(c, t, cheap.Never ? null : CountOrAbsent(cheap), cheap.Test != null));
        return (new Folded([.. statements, .. folded.Body], folded.Returns), "ToDictionary: " + (cheap.Never ? "no cheap count, the enumerator of the iterator" : "the cheap count of the iterator, then the enumerator"));
    }

    internal static ImmutableArray<Stmt> Rewrite(IEnumerable<Stmt> body, Func<Stmt, Stmt> change) => [.. body.Select(s => Rewrite(s, change))];

    private static Stmt Rewrite(Stmt statement, Func<Stmt, Stmt> change) => change(statement switch
    {
        If branch => branch with { Then = Rewrite(branch.Then, change), Else = Rewrite(branch.Else, change) },
        EnumerateLoop loop => loop with { Body = Rewrite(loop.Body, change) },
        WhileLoop loop => loop with { Body = Rewrite(loop.Body, change) },
        TryFinally guarded => guarded with { Body = Rewrite(guarded.Body, change), Finally = Rewrite(guarded.Finally, change) },
        _ => statement,
    });
}

internal sealed record Cheapness(Expr? Test, Expr? Count, bool Observable)
{
    internal bool Never => Count == null;

    internal bool Always => Count != null && Test == null;

    internal Cheapness Plus(int values) => Count == null ? this : this with { Count = AppendPrependAnswers.Plus(Count, values) };
}
