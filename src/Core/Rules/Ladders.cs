// Count.cs, AnyAll.cs, First.cs, Last.cs, ElementAt.cs, Contains.cs and ToCollection.cs, v10.0.0 (MIT, (c) .NET Foundation and Contributors; see THIRD-PARTY-NOTICES.md): the terminal ladders, in the order of the BCL.
using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Core.Rules;

/// <summary>A rule found that the BCL's behaviour cannot be reproduced for the plan (a decline with its BCL reference), or that the plan is outside what the rules do for a reason that is not a BCL matter (out of scope).</summary>
public sealed class RuleStop(Reason? reason, string? outOfScope) : Exception(reason?.Why ?? outOfScope)
{
    public Reason? Reason { get; } = reason;

    public string? OutOfScope { get; } = outOfScope;
}

/// <summary>
/// One ladder per terminal (3.4): the terminal tests the traits of the outermost node and either answers (an override of the iterator class: `GetCount`, `TryGetLast`, ...) or streams (the enumerator of the node). The rung it took is part of the evidence.
/// Over a source with no operator the BCL call is already the best loop there is, so there is nothing to fuse; over a source with no operator and a predicate the BCL loops over the array (TryGetSpan), which is the one case written here.
/// </summary>
internal static class Ladders
{
    internal static (Folded Folded, string Rung) Compile(AnswerContext c, Resolved resolved)
        => c.Plan.Source is ArraySource && DefaultsLeading(c.Plan) is > 0 and var leading ? Split(c, resolved, leading) : Chain(c, resolved);

    private static (Folded Folded, string Rung) Chain(AnswerContext c, Resolved resolved)
        => resolved.Top == null ? BareSource(c) : OverChain(c, resolved.Top);

    private static int DefaultsLeading(QueryPlan plan) => plan.Operators.TakeWhile(o => o is DefaultIfEmptyOp).Count();

    // DefaultIfEmpty.cs: `source is TSource[] { Length: > 0 }` returns the array itself, so the operators after the leading DefaultIfEmpty calls run over the array; an array with no item is wrapped by the iterator. The test is the one the BCL makes.
    private static (Folded, string) Split(AnswerContext c, Resolved resolved, int leading)
    {
        var plain = c.Plan with { Operators = c.Plan.Operators.RemoveRange(0, leading) };
        var over = c.Over(plain);
        var (none, noneRung) = Chain(c, resolved);
        (Folded, string) kept;
        try { kept = Chain(over, Resolver.Resolve(plain)); }
        // Nothing follows the leading calls and the BCL call over the array is already the loop (nothing to fuse): the answers over the iterator are the answers over the array.
        catch (RuleStop stop) when (stop.Reason == null && plain.Operators.Length == 0) { return (none, noneRung); }
        var (items, itemsRung) = kept;
        var test = new Binary(BinaryOp.Greater, new ReadCount(c.SourceRef, SourceKind.Array), new IntConst(0));
        return (new Folded([new If(test, items.Body, none.Body)], items.Returns), "DefaultIfEmpty: an array with items is returned as it is (" + itemsRung + "); an array with none is wrapped (" + noneRung + ")");
    }

    private static (Folded, string) OverChain(AnswerContext c, IterNode top) => top.IsAppendPrepend && AppendPrependAnswers.Answers(c.Plan.Terminal) ? AppendPrependAnswers.Compile(c, top) : top.IsDefaultIfEmpty && DefaultIfEmptyAnswers.Answers(c.Plan.Terminal) ? DefaultIfEmptyAnswers.Compile(c, top) : c.Plan.Terminal switch
    {
        CountT { Long: true, Predicate: { } p } => (Predicated(c, top, p, new ConsumeCount(Long: true)), "LongCount(predicate): foreach over the iterator, a checked long"),
        CountT { Long: true } => (Streams.Fold(c, top, ListAccess.Enumerator, new ConsumeCount(Long: true)), "LongCount: the enumerator of the iterator, a checked long"),
        CountT { Predicate: { } p } => (Predicated(c, top, p, new ConsumeCount()), "Count(predicate): foreach over the iterator"),
        AnyT { Predicate: { } p } => (Predicated(c, top, p, new ConsumeAny()), "Any(predicate): foreach over the iterator"),
        AllT { Predicate: var p } => (Streams.Fold(c, top, ListAccess.Enumerator, new ConsumeAll(), filter: p.Id, negate: true), "All(predicate): foreach over the iterator"),
        FirstT { Predicate: { } p } t => (Predicated(c, top, p, new ConsumeFirst(t.OrDefault, ThrowKind.NoMatch)), "First(predicate): foreach over the iterator"),
        LastT { Predicate: { } p } t => (Predicated(c, top, p, new ConsumeLast(t.OrDefault, ThrowKind.NoMatch)), "Last(predicate): the enumerator, the last match"),
        CountT => Count(c, top),
        AnyT => Any(c, top),
        FirstT t => First(c, top, t.OrDefault),
        LastT t => Last(c, top, t.OrDefault),
        ElementAtT t => ElementAt(c, top, t.OrDefault),
        ContainsT => Contains(c, top),
        NumericT t => Numeric(c, top, t),
        SingleT t => Single(c, top, t),
        ExtremeT t => (Streams.Fold(c, top, ListAccess.Enumerator, GenericConsumer(c, t), map: t.Selector), ExtremeRung(t) + ": the loop over the iterator's enumerator"),
        ExtremeByT t => (Streams.Fold(c, top, ListAccess.Enumerator, ExtremeByConsumer(c, t, AnswerContext.T(top.Output))), (t.Max ? "MaxBy" : "MinBy") + ": the loop over the iterator's enumerator"),
        AggregateT t => (Streams.Fold(c, top, ListAccess.Enumerator, AggregateConsumer(c, t, top.Output)), "Aggregate: the loop over the iterator's enumerator"),
        ToHashSetT t => (Streams.Fold(c, top, ListAccess.Enumerator, new ConsumeToHashSet(AnswerContext.T(top.Output), t.Comparer == null ? null : c.ValueRef)), "ToHashSet: new HashSet(source), the enumerator of the iterator"),
        ToDictionaryT t when top.IsSelectOverAppendPrepend => AppendPrependAnswers.ToDictionary(c, top, t),
        ToDictionaryT t when top.IsSelectOverDefaultIfEmpty => DefaultIfEmptyAnswers.ToDictionary(c, top, t),
        ToDictionaryT t => (Streams.Fold(c, top, ListAccess.Enumerator, DictionaryConsumer(c, t, top.IsIndexedSelect ? new ReadCount(c.SourceRef, top.IsArray ? SourceKind.Array : SourceKind.List) : null)), "ToDictionary: " + (top.IsIndexedSelect ? "the cheap count of the iterator, then the enumerator" : "no cheap count, the enumerator of the iterator")),
        ToArrayT => ToArrayOf(c, top),
        ToListT => ToListOf(c, top),
        _ => throw new RuleStop(null, "the terminal is not registered"),
    };

    // Sum.cs, Average.cs, Min.cs, Max.cs and MaxMin.cs: over an iterator the source is not a span, so each is a loop over the iterator's enumerator; the selector of the terminal, when it has one, runs on each item after the selectors of the chain.
    private static (Folded, string) Numeric(AnswerContext c, IterNode top, NumericT t) =>
        (Streams.Fold(c, top, ListAccess.Enumerator, NumericConsumer(t), map: t.Selector), NumericRung(t) + ": the loop over the iterator's enumerator");

    private static Consumer NumericConsumer(NumericT t)
    {
        var kind = new TypeRef(t.Kind);
        var wide = t.Kind == "float" ? new TypeRef("double") : t.Kind == "int" ? new TypeRef("long") : kind;
        var optional = t.Nullable ? "?" : "";
        TypeRef Of(string name) => new(name + optional);
        return t switch
        {
            SumT => new ConsumeSum(t.Kind == "float" ? new TypeRef("double") : kind, Of(t.Kind), t.Nullable),
            AverageT => new ConsumeAverage(wide, t.Kind is "int" or "long" or "float" ? new TypeRef("double") : kind, Of(t.Kind is "int" or "long" ? "double" : t.Kind), t.Nullable),
            MinT => new ConsumeExtreme(false, t.Kind is "float" or "double", t.Nullable),
            _ => new ConsumeExtreme(true, t.Kind is "float" or "double", t.Nullable),
        };
    }

    private static string NumericRung(NumericT t) => t switch { SumT => "Sum", AverageT => "Average", MinT => "Min", _ => "Max" } + (t.Nullable ? " of nullables" : "") + (t.Selector == null ? "" : "(selector)");

    // Single.cs, `TryGetSingle`: over an iterator the source is no IList (the `is IList<T>` branch is the bare array and List), so the enumerator is read: the first item, then one more item to see that there is none (the predicate form tests every later item).
    private static (Folded, string) Single(AnswerContext c, IterNode top, SingleT t) =>
        (Streams.Fold(c, top, ListAccess.Enumerator, SingleConsumer(c, t), filter: t.Predicate?.Id), "Single" + (t.OrDefault ? "OrDefault" : "") + (t.Predicate == null ? "" : "(predicate)") + ": the loop over the iterator's enumerator");

    private static ConsumeSingle SingleConsumer(AnswerContext c, SingleT t) =>
        new(t.OrDefault, t.Predicate == null ? ThrowKind.NoElements : ThrowKind.NoMatch, t.Predicate == null ? ThrowKind.MoreThanOne : ThrowKind.MoreThanOneMatch, t.Default == null ? null : c.ValueRef);

    private static string ExtremeRung(ExtremeT t) => (t.Max ? "Max" : "Min") + (t.Selector == null ? "" : "(selector)") + (t.Comparer == null ? "" : "(comparer)");

    private static Consumer GenericConsumer(AnswerContext c, ExtremeT t) => new ConsumeGenericExtreme(t.Max, AnswerContext.T(t.Type), t.AcceptsNull, t.Comparer == null ? null : c.ValueRef);

    private static Consumer ExtremeByConsumer(AnswerContext c, ExtremeByT t, TypeRef element) =>
        new ConsumeExtremeBy(t.Max, t.KeySelector.Id, AnswerContext.T(t.Key), element, t.KeyAcceptsNull, t.ElementAcceptsNull, t.Comparer == null ? null : c.ValueRef);

    internal static Consumer DictionaryConsumer(AnswerContext c, ToDictionaryT t, Expr? count, bool mayBeAbsent = false) =>
        new ConsumeToDictionary(t.KeySelector.Id, t.ElementSelector?.Id, AnswerContext.T(t.Key), AnswerContext.T(t.Value), t.Comparer == null ? null : c.ValueRef, count, mayBeAbsent);

    private static Consumer AggregateConsumer(AnswerContext c, AggregateT t, ElementType item)
    {
        var accumulator = AnswerContext.T(t.Seed?.Type ?? item);
        return new ConsumeAggregate(t.Func.Id, accumulator, t.ResultSelector == null ? accumulator : AnswerContext.T(t.ResultSelector.Output), t.Seed == null ? null : c.ValueRef, t.ResultSelector?.Id);
    }

    // The terminals with a predicate over an iterator: Enumerable.X(source, predicate) runs a foreach over the iterator (TryGetSpan is false for it), so the iterator's own stream is read and the predicate is one more step.
    private static Folded Predicated(AnswerContext c, IterNode top, LambdaSlot predicate, Consumer consumer) => Streams.Fold(c, top, ListAccess.Enumerator, consumer, filter: predicate.Id);

    internal static (Folded, string) Count(AnswerContext c, IterNode top) => top.IsAppendPrepend ? AppendPrependAnswers.Count(c, top) : top.IsDefaultIfEmpty ? DefaultIfEmptyAnswers.Compile(c, top) : top.IsIndexedSelect
        ? (IndexedAnswers.GetCount(c, top), "Iterator.GetCount(onlyIfCheap: false): the selector of every element")
        : (Streams.Fold(c, top, ListAccess.Span, new ConsumeCount()), "Iterator.GetCount(onlyIfCheap: false)");

    internal static (Folded, string) Any(AnswerContext c, IterNode top) => top.IsAppendPrepend || top.IsSelectOverAppendPrepend ? AppendPrependAnswers.Any(c, top) : top.IsDefaultIfEmpty || top.IsSelectOverDefaultIfEmpty ? DefaultIfEmptyAnswers.Any(c, top) : top.IsIndexedSelect
        ? (IndexedAnswers.Any(c, top), "Iterator.GetCount(onlyIfCheap: true)")
        : (Streams.Fold(c, top, ListAccess.Span, new ConsumeAny()), "Iterator.GetCount(onlyIfCheap: true) is -1, then TryGetFirst");

    internal static (Folded, string) First(AnswerContext c, IterNode top, bool orDefault) => top.IsAppendPrepend || top.IsSelectOverAppendPrepend ? AppendPrependAnswers.First(c, top, orDefault) : top.IsDefaultIfEmpty || top.IsSelectOverDefaultIfEmpty ? DefaultIfEmptyAnswers.First(c, top, orDefault) : top.IsIndexedSelect
        ? (IndexedAnswers.First(c, top, orDefault), "Iterator.TryGetFirst")
        : (Streams.Fold(c, top, ListAccess.Span, new ConsumeFirst(orDefault)), "Iterator.TryGetFirst");

    internal static (Folded, string) Last(AnswerContext c, IterNode top, bool orDefault)
    {
        if (top.IsAppendPrepend || top.IsSelectOverAppendPrepend) return AppendPrependAnswers.Last(c, top, orDefault);
        if (top.IsDefaultIfEmpty || top.IsSelectOverDefaultIfEmpty) return DefaultIfEmptyAnswers.Last(c, top, orDefault);
        if (top.IsIndexedSelect) return (IndexedAnswers.Last(c, top, orDefault), "Iterator.TryGetLast");
        if ((top.IsArray || top.IsList) && top.HasPredicate) return (BackwardLast(c, top, orDefault), "Iterator.TryGetLast: from the end of the array");
        var consumer = new ConsumeLast(orDefault, ThrowKind.NoElements, AnswerContext.Ids(top.Selectors), AnswerContext.T(top.Output));
        return (Streams.Fold(c, top, ListAccess.Span, consumer, selectors: false), "Iterator.TryGetLast: the enumerator, the selector of the last element");
    }

    internal static (Folded, string) ElementAt(AnswerContext c, IterNode top, bool orDefault)
    {
        if (top.IsAppendPrepend || top.IsSelectOverAppendPrepend) return AppendPrependAnswers.ElementAt(c, top, orDefault);
        if (top.IsDefaultIfEmpty || top.IsSelectOverDefaultIfEmpty) return DefaultIfEmptyAnswers.ElementAt(c, top, orDefault);
        if (top.IsIndexedSelect) return (IndexedAnswers.ElementAt(c, top, orDefault), "Iterator.TryGetElementAt: by index");
        var consumer = new ConsumeElementAt(c.ValueRef, orDefault, AnswerContext.Ids(top.Selectors), AnswerContext.T(top.Output));
        return (Streams.Fold(c, top, ListAccess.Span, consumer, selectors: false), "Iterator.TryGetElementAt: the enumerator, the selector of the element found");
    }

    // Contains of an iterator: the loop of its class. A List or IList select reads the count once and each element by index, a List where reads the list through its enumerator, every other class loops over its source.
    internal static (Folded, string) Contains(AnswerContext c, IterNode top) => top.IsAppendPrepend ? AppendPrependAnswers.Contains(c, top) : top.IsDefaultIfEmpty ? DefaultIfEmptyAnswers.Contains(c, top) : top.Class is BclClass.ListSelectIterator or BclClass.IListSelectIterator
        ? (IndexedAnswers.Contains(c, top), "Iterator.Contains: by index")
        : (Streams.Fold(c, top, ListAccess.Enumerator, new ConsumeContains(c.ValueRef)), "Iterator.Contains");

    internal static (Folded, string) ToArrayOf(AnswerContext c, IterNode top) => top.IsAppendPrepend || top.IsSelectOverAppendPrepend ? AppendPrependAnswers.ToArray(c, top) : top.IsDefaultIfEmpty || top.IsSelectOverDefaultIfEmpty ? DefaultIfEmptyAnswers.ToArray(c, top) : ToCollection(c, top, array: true);

    internal static (Folded, string) ToListOf(AnswerContext c, IterNode top) => top.IsAppendPrepend || top.IsSelectOverAppendPrepend ? AppendPrependAnswers.ToList(c, top) : top.IsDefaultIfEmpty || top.IsSelectOverDefaultIfEmpty ? DefaultIfEmptyAnswers.ToList(c, top) : ToCollection(c, top, array: false);

    private static (Folded, string) ToCollection(AnswerContext c, IterNode top, bool array)
    {
        var name = array ? "Iterator.ToArray" : "Iterator.ToList";
        if (top.IsIndexedSelect) return (array ? IndexedAnswers.ToArray(c, top) : IndexedAnswers.ToList(c, top), name + ": the exact size, each element selected into its place");
        return (Streams.Fold(c, top, ListAccess.Span, array ? new ConsumeToArray() : new ConsumeToList()), name + ": a growth buffer");
    }

    // ArrayWhereIterator.TryGetLast and ListWhereIterator.TryGetLast (and their WhereSelect forms): the predicate runs from the end of the array until it holds, and the selector runs once, on that element.
    private static Folded BackwardLast(AnswerContext c, IterNode top, bool orDefault)
    {
        var prologue = new List<Stmt>();
        Expr source = c.SourceRef;
        if (top.IsList)
        {
            var span = c.Builder.NewLocal("span", new TypeRef(RuntimeNames.SpanOf(top.Input.Display)));
            prologue.Add(c.Builder.DeclareLocal(span, new ListAsSpan(c.SourceRef, AnswerContext.T(top.Input))));
            source = new LocalRef(span);
        }
        var index = c.Builder.NewLocal("index", AnswerContext.Int);
        var item = c.Builder.NewLocal("item", AnswerContext.T(top.Input));
        var step = new Stmt[]
        {
            c.Builder.DeclareLocal(item, new ReadAt(source, new LocalRef(index), SourceKind.Array)),
            new If(AnswerContext.Test(top.Predicates, new LocalRef(item)),
                [new Return(AnswerContext.Select(
                    top.Selectors, new ReadAt(source, new LocalRef(index), SourceKind.Array)))], []),
            new Assign(index, new Binary(BinaryOp.Subtract, new LocalRef(index), new IntConst(1))),
        };
        var loop = new WhileLoop(c.Builder.NewLevel(), new Binary(BinaryOp.GreaterOrEqual, new LocalRef(index), new IntConst(0)), [.. step]);
        var start = c.Builder.DeclareLocal(index, new Binary(BinaryOp.Subtract, new ReadCount(source, SourceKind.Array), new IntConst(1)));
        Stmt missing = orDefault ? new Return(new DefaultOf(AnswerContext.T(top.Output))) : new Throw(ThrowKind.NoElements, null);
        return new Folded([.. prologue, start, loop, missing], AnswerContext.T(top.Output));
    }

    // Over the source itself. Only the predicate overloads over an array are written (the span loop of Count.cs, AnyAll.cs, First.cs, and the IList loop of Last.cs); a List or any other source takes TryGetSpan or `is IList`, which the exact run-time type decides.
    private static (Folded, string) BareSource(AnswerContext c)
    {
        if (c.Plan.Terminal is NumericT { Selector: not null } numeric) return NumericOverSource(c, numeric);
        // Min, Max, MinBy and MaxBy of a generic type take no span: the BCL loops over the enumerator of the source whatever class it has, as it does for the selector forms above.
        if (c.Plan.Terminal is ExtremeT extreme) return (BareFold(c, GenericConsumer(c, extreme), extreme.Selector), ExtremeRung(extreme) + ": the loop over the source");
        if (c.Plan.Terminal is ExtremeByT by) return (BareFold(c, ExtremeByConsumer(c, by, AnswerContext.T(c.Plan.Source.Element)), null), (by.Max ? "MaxBy" : "MinBy") + ": the loop over the source");
        if (c.Plan.Terminal is SequenceEqualT equal) return (SequenceEqualBare(c, equal), "SequenceEqual: the tests of SequenceEqual.cs on the two run-time types");
        if (c.Plan.Terminal is ToDictionaryT dictionary) return BareDictionary(c, dictionary);
        if (c.Plan.Terminal is CountT { Long: true }) throw new RuleStop(null, "nothing to fuse: LongCount over the source itself is already the enumerator loop");
        if (c.Plan.Terminal is not (CountT { Predicate: not null } or AnyT { Predicate: not null } or AllT or FirstT { Predicate: not null } or LastT { Predicate: not null } or SingleT { Predicate: not null } or AggregateT)) throw new RuleStop(null, "nothing to fuse: the BCL call over the source is already the loop");
        if (c.Plan.Source is not ArraySource) throw new RuleStop(new Reason(new BclRef("Enumerable.cs", "TryGetSpan"), "the loop of the predicate overload depends on the exact run-time type of the source (a span for T[] and List<T>, the enumerator otherwise), which generated code cannot ask without GetType"), null);
        return BareArray(c);
    }

    // With a selector the BCL loops over `source` with a foreach, whatever class the source has (no span is asked for), so the loop is the plan's own: an array by index, a List through its enumerator, any other source through its enumerator.
    // Without a selector the BCL takes a span of an array or a List (vectorized for Sum and the integer Min and Max), so the call of the BCL stays (nothing to fuse above).
    private static (Folded, string) NumericOverSource(AnswerContext c, NumericT t) => (BareFold(c, NumericConsumer(t), t.Selector), NumericRung(t) + ": the loop over the source");

    private static Folded BareFold(AnswerContext c, Consumer consumer, LambdaSlot? map)
    {
        var element = AnswerContext.T(c.Plan.Source.Element);
        var kind = c.Plan.Source switch { ArraySource => SourceKind.Array, ListSource => SourceKind.List, _ => SourceKind.Sequence };
        Producer producer = new Enumerate(c.SourceRef, kind, element);
        if (map != null) producer = new Pipe(producer, new Map(map.Id, AnswerContext.T(map.Output)));
        return ProducerFold.Fold(c.Builder, producer, consumer);
    }

    private static (Folded, string) BareArray(AnswerContext c)
    {
        var element = c.Plan.Source.Element;
        var leaf = new Enumerate(c.SourceRef, SourceKind.Array, AnswerContext.T(element));
        switch (c.Plan.Terminal)
        {
            case CountT { Predicate: { } p }: return (Plain(c, leaf, p, new ConsumeCount(Checked: false)), "Count(predicate): the span loop");
            case AnyT { Predicate: { } p }: return (Plain(c, leaf, p, new ConsumeAny()), "Any(predicate): the span loop");
            case AggregateT t: return (ProducerFold.Fold(c.Builder, leaf, AggregateConsumer(c, t, c.Plan.Source.Element)), "Aggregate: the span loop");
            case SingleT { Predicate: { } p } t: return (Plain(c, leaf, p, SingleConsumer(c, t)), "Single(predicate): the span loop");
            case AllT { Predicate: var p }: return (ProducerFold.Fold(c.Builder, new Pipe(leaf, new Filter(p.Id, Negate: true)), new ConsumeAll()), "All(predicate): the span loop");
            case FirstT { Predicate: { } p } t: return (Plain(c, leaf, p, new ConsumeFirst(t.OrDefault, ThrowKind.NoMatch)), "First(predicate): the span loop");
            case LastT { Predicate: { } p } t: return (LastOfArray(c, p, t.OrDefault), "Last(predicate): the IList loop from the end");
            default: throw new RuleStop(null, "the terminal is not registered");
        }
    }

    // ToCollection.cs ToDictionary over a source itself: an array or a List<T> is read as a span after the count has been read (a count of zero answers the empty dictionary without a loop); any other source takes `TryGetNonEnumeratedCount` or an
    // enumerator by its run-time class, which generated code cannot ask without GetType.
    private static (Folded, string) BareDictionary(AnswerContext c, ToDictionaryT t)
    {
        if (c.Plan.Source is not (ArraySource or ListSource))
            throw new RuleStop(new Reason(new BclRef("ToCollection.cs", "ToDictionary"), "the loop depends on the exact run-time type of the source (a span for T[] and List<T>, the count and the enumerator otherwise), which generated code cannot ask without GetType"), null);
        var element = AnswerContext.T(c.Plan.Source.Element);
        var array = c.Plan.Source is ArraySource;
        var prologue = new List<Stmt>();
        Expr source = c.SourceRef;
        if (!array)
        {
            var span = c.Builder.NewLocal("span", new TypeRef(RuntimeNames.SpanOf(c.Plan.Source.Element.Display)));
            prologue.Add(c.Builder.DeclareLocal(span, new ListAsSpan(c.SourceRef, element)));
            source = new LocalRef(span);
        }
        // The count is read through ICollection<T> (TryGetNonEnumeratedCount), so a List<T> subclass that reimplements the interface member is seen.
        Expr count = new ReadCount(c.SourceRef, SourceKind.Array);
        if (!array)
        {
            var collection = c.Builder.NewLocal("collection", new TypeRef($"global::System.Collections.Generic.ICollection<{c.Plan.Source.Element.Display}>"));
            prologue.Add(c.Builder.DeclareLocal(collection, new AsType(c.SourceRef, collection.Type)));
            count = new ReadCount(new LocalRef(collection), SourceKind.List);
        }
        var folded = ProducerFold.Fold(c.Builder, new Enumerate(source, SourceKind.Array, element), DictionaryConsumer(c, t, count));
        return (new Folded([.. prologue, .. folded.Body], folded.Returns), "ToDictionary: the span loop after the count");
    }

    // SequenceEqual.cs on a source itself, the tests it makes on the run-time types (only interfaces, never GetType): both ICollection<T> and the counts differ is false, both IList<T> compares by index (the span path of arrays and lists
    // makes the same comparisons), otherwise the two enumerators are taken (first, second), walked together and disposed (second, first).
    private static Folded SequenceEqualBare(AnswerContext c, SequenceEqualT t)
    {
        var element = AnswerContext.T(c.Plan.Source.Element);
        TypeRef Of(string name) => new($"global::System.Collections.Generic.{name}<{element.Display}>");
        var b = c.Builder;
        var second = new ParameterRef(c.Value!);
        var comparer = b.NewLocal("comparer", Of("IEqualityComparer"));
        var firstCollection = b.NewLocal("firstCollection", Of("ICollection"));
        var secondCollection = b.NewLocal("secondCollection", Of("ICollection"));
        var firstList = b.NewLocal("firstList", Of("IList"));
        var secondList = b.NewLocal("secondList", Of("IList"));
        var count = b.NewLocal("count", AnswerContext.Int);
        var index = b.NewLocal("index", AnswerContext.Int);
        var first = b.NewLocal("first", Of("IEnumerator"));
        var other = b.NewLocal("second", Of("IEnumerator"));
        Expr False = new BoolConst(false);
        static Expr NotNull(LocalVar local) => new IsNull(new LocalRef(local), Negated: true);
        Expr Same(Expr left, Expr right) => new EqualsBy(new LocalRef(comparer), left, right);
        var byIndex = new Stmt[]
        {
            b.DeclareLocal(count, new ReadCount(new LocalRef(firstCollection), SourceKind.List)),
            b.DeclareLocal(index, new IntConst(0)),
            new WhileLoop(b.NewLevel(), new Binary(BinaryOp.Less, new LocalRef(index), new LocalRef(count)),
            [
                new If(new Unary(UnaryOp.Not, Same(new ReadAt(new LocalRef(firstList), new LocalRef(index), SourceKind.List), new ReadAt(new LocalRef(secondList), new LocalRef(index), SourceKind.List))), [new Return(False)], []),
                new Assign(index, new Binary(BinaryOp.Add, new LocalRef(index), new IntConst(1))),
            ]),
            new Return(new BoolConst(true)),
        };
        var collections = new Stmt[]
        {
            new If(new Binary(BinaryOp.NotEqual, new ReadCount(new LocalRef(firstCollection), SourceKind.List), new ReadCount(new LocalRef(secondCollection), SourceKind.List)), [new Return(False)], []),
            b.DeclareLocal(firstList, new AsType(new LocalRef(firstCollection), Of("IList"))),
            b.DeclareLocal(secondList, new AsType(new LocalRef(secondCollection), Of("IList"))),
            new If(new Binary(BinaryOp.And, NotNull(firstList), NotNull(secondList)), [.. byIndex], []),
        };
        var walk = new Stmt[]
        {
            new WhileLoop(b.NewLevel(), new MoveNextOf(first),
            [
                new If(new Unary(UnaryOp.Not, new Binary(BinaryOp.And, new MoveNextOf(other), Same(new CurrentOf(first), new CurrentOf(other)))), [new Return(False)], []),
            ]),
            new Return(new Unary(UnaryOp.Not, new MoveNextOf(other))),
        };
        var body = new Stmt[]
        {
            b.DeclareLocal(comparer, new ComparerOr(element, c.Value2Ref, Equality: true)),
            b.DeclareLocal(firstCollection, new AsType(c.SourceRef, Of("ICollection"))),
            b.DeclareLocal(secondCollection, new AsType(second, Of("ICollection"))),
            new If(new Binary(BinaryOp.And, NotNull(firstCollection), NotNull(secondCollection)), [.. collections], []),
            b.DeclareLocal(first, new GetEnumeratorOf(c.SourceRef, element)),
            new TryFinally(
            [
                b.DeclareLocal(other, new GetEnumeratorOf(second, element)),
                new TryFinally([.. walk], [new DisposeEnumerator(other)]),
            ], [new DisposeEnumerator(first)]),
        };
        return new Folded([.. body], AnswerContext.Bool);
    }

    private static Folded Plain(AnswerContext c, Producer leaf, LambdaSlot predicate, Consumer consumer) =>
        ProducerFold.Fold(c.Builder, new Pipe(leaf, new Filter(predicate.Id)), consumer);

    private static Folded LastOfArray(AnswerContext c, LambdaSlot predicate, bool orDefault)
    {
        var element = AnswerContext.T(c.Plan.Source.Element);
        var index = c.Builder.NewLocal("index", AnswerContext.Int);
        var result = c.Builder.NewLocal("result", element);
        var step = new Stmt[]
        {
            c.Builder.DeclareLocal(result, new ReadAt(c.SourceRef, new LocalRef(index), SourceKind.Array)),
            new If(AnswerContext.Call(predicate, new LocalRef(result)), [new Return(new LocalRef(result))], []),
            new Assign(index, new Binary(BinaryOp.Subtract, new LocalRef(index), new IntConst(1))),
        };
        var loop = new WhileLoop(c.Builder.NewLevel(), new Binary(BinaryOp.GreaterOrEqual, new LocalRef(index), new IntConst(0)), [.. step]);
        var start = c.Builder.DeclareLocal(index, new Binary(BinaryOp.Subtract, new ReadCount(c.SourceRef, SourceKind.Array), new IntConst(1)));
        Stmt missing = orDefault ? new Return(new DefaultOf(element)) : new Throw(ThrowKind.NoMatch, null);
        return new Folded([start, loop, missing], element);
    }
}
