// Part of the statement language of docs/design-stage-composition.md, 3.3.
using System.Collections.Immutable;

namespace Neemle.LinqLite.Core.Code;

/// <summary>The consumers of <see cref="ProducerFold"/>: what a terminal does with each item and after the last one, one case each.</summary>
internal static class FoldConsumers
{
    private static readonly TypeRef IntType = ProducerFold.IntType;
    private static readonly TypeRef BoolType = ProducerFold.BoolType;

    internal static ProducerFold.Tail Apply(ProducerFold.FoldState state, Consumer consumer) => consumer switch
    {
        ConsumeCount count => Count(state, count),
        ConsumeAny => Any(state),
        ConsumeAll => All(state),
        ConsumeSingle single => Single(state, single),
        ConsumeGenericExtreme extreme => GenericExtreme(state, extreme),
        ConsumeExtremeBy by => ExtremeBy(state, by),
        ConsumeAggregate aggregate => Aggregate(state, aggregate),
        ConsumeSum sum => Sum(state, sum),
        ConsumeAverage average => Average(state, average),
        ConsumeExtreme extreme => Extreme(state, extreme),
        ConsumeFirst first => First(state, first),
        ConsumeLast last => Last(state, last),
        ConsumeElementAt at => ElementAt(state, at),
        ConsumeContains contains => Contains(state, contains),
        ConsumeToHashSet hashSet => ToHashSet(state, hashSet),
        ConsumeToDictionary dictionary => ToDictionary(state, dictionary),
        ConsumeToArray toArray => ToCollection(state, array: true, toArray.Extra),
        ConsumeToList => ToCollection(state, array: false, null),
        ConsumeFill fill => Fill(state, fill),
        ConsumeAddTo add => AddTo(state, add),
        _ => throw new ArgumentException("unknown consumer", nameof(consumer)),
    };

    private static ProducerFold.Tail Plain(TypeRef returns, params Stmt[] after) => new([], [.. after], [], returns);

    private static ProducerFold.Tail Count(ProducerFold.FoldState state, ConsumeCount consume)
    {
        var type = consume.Long ? new TypeRef("long") : IntType;
        var count = state.Builder.NewLocal("count", type);
        state.Before.Add(state.Builder.DeclareLocal(count, consume.Long ? new DefaultOf(type) : new IntConst(0)));
        state.Body.Add(new Assign(count, new Binary(BinaryOp.Add, new LocalRef(count), new IntConst(1), Checked: consume.Checked)));
        return Plain(type, new Return(new LocalRef(count)));
    }

    private static ProducerFold.Tail Any(ProducerFold.FoldState state)
    {
        state.Body.Add(new Return(new BoolConst(true)));
        return Plain(BoolType, new Return(new BoolConst(false)));
    }

    private static Expr Widen(Expr value, TypeRef from, TypeRef to) => from == to ? value : new ConvertTo(value, to);

    // The type under a nullable item (`int?` is `int`) and the item's value: the unwrapped value of the Nullable.
    private static TypeRef Under(TypeRef type) => type.Display.EndsWith('?') ? new TypeRef(type.Display[..^1]) : type;

    private static Expr Value(Expr item, TypeRef type) => new ValueOrDefault(item, Under(type));

    // Sum.cs: `TAccumulator sum = TAccumulator.Zero; foreach (value) { checked { sum += TAccumulator.CreateChecked(value); } } return TResult.CreateTruncating(sum);` The nullable forms add only the items that have a value.
    private static ProducerFold.Tail Sum(ProducerFold.FoldState state, ConsumeSum consume)
    {
        var sum = state.Builder.NewLocal("sum", consume.Accumulator);
        state.Before.Add(state.Builder.DeclareLocal(sum, new DefaultOf(consume.Accumulator)));
        Stmt add = new Assign(sum, new Binary(BinaryOp.Add, new LocalRef(sum), Widen(consume.Nullable ? Value(state.Current, state.CurrentType) : state.Current, Under(state.CurrentType), consume.Accumulator), Checked: true));
        state.Body.Add(consume.Nullable ? new If(new HasValue(state.Current), [add], []) : add);
        return Plain(consume.Result, new Return(Widen(new LocalRef(sum), consume.Accumulator, consume.Result)));
    }

    // Average.cs: the first item is the sum and the count is 1, each other item is added checked and counted; `TResult.CreateChecked(sum) / TResult.CreateChecked(count)`; no item throws. The nullable forms start at the first item that has a value,
    // skip the ones that have none, and give null when there is no value.
    private static ProducerFold.Tail Average(ProducerFold.FoldState state, ConsumeAverage consume)
    {
        var sum = state.Builder.NewLocal("sum", consume.Accumulator);
        var count = state.Builder.NewLocal("count", new TypeRef("long"));
        state.Before.Add(state.Builder.DeclareLocal(sum, new DefaultOf(consume.Accumulator)));
        state.Before.Add(state.Builder.DeclareLocal(count, new DefaultOf(new TypeRef("long"))));
        var item = Widen(consume.Nullable ? Value(state.Current, state.CurrentType) : state.Current, Under(state.CurrentType), consume.Accumulator);
        Stmt step = new If(new Binary(BinaryOp.Equal, new LocalRef(count), new IntConst(0)),
            [new Assign(sum, item)],
            [new Assign(sum, new Binary(BinaryOp.Add, new LocalRef(sum), item, Checked: true))]);
        Stmt counted = new Assign(count, new Binary(BinaryOp.Add, new LocalRef(count), new IntConst(1)));
        if (consume.Nullable) state.Body.Add(new If(new HasValue(state.Current), [step, counted], []));
        else { state.Body.Add(step); state.Body.Add(counted); }
        Expr quotient = new Binary(BinaryOp.Divide, Widen(new LocalRef(sum), consume.Accumulator, consume.Result), Widen(new LocalRef(count), new TypeRef("long"), consume.Result));
        Stmt none = consume.Nullable ? new Return(new NullConst()) : new Throw(ThrowKind.NoElements, null);
        return Plain(consume.Final, new If(new Binary(BinaryOp.Equal, new LocalRef(count), new IntConst(0)), [none], []), new Return(Widen(quotient, consume.Result, consume.Final)));
    }

    // Min.cs, Max.cs and MaxMin.cs, the enumerator loops. An integer or a decimal: the first item is the value, a later one replaces it when it is smaller (larger). A float or a double (NaN below every value):
    // Min returns at the first NaN, the first item or a later one; Max replaces a NaN value by the next item and compares only once the value is no NaN.
    private static ProducerFold.Tail Extreme(ProducerFold.FoldState state, ConsumeExtreme consume)
    {
        if (consume.Nullable) return NullableExtreme(state, consume);
        var type = state.CurrentType;
        var found = state.Builder.NewLocal("found", BoolType);
        var value = state.Builder.NewLocal("value", type);
        state.Before.Add(state.Builder.DeclareLocal(found, new BoolConst(false)));
        state.Before.Add(state.Builder.DeclareLocal(value, new DefaultOf(type)));
        var item = state.Current;
        var better = new Binary(consume.Max ? BinaryOp.Greater : BinaryOp.Less, item, new LocalRef(value));
        Stmt replace = new Assign(value, item);
        if (!consume.Floating)
            state.Body.Add(new If(new Unary(UnaryOp.Not, new LocalRef(found)), [replace, new Assign(found, new BoolConst(true))], [new If(better, [replace], [])]));
        else if (consume.Max)
            state.Body.Add(new If(new Unary(UnaryOp.Not, new LocalRef(found)), [replace, new Assign(found, new BoolConst(true))], [new If(new IsNaN(new LocalRef(value), type), [replace], [new If(better, [replace], [])])]));
        else
        {
            Stmt stopAtNaN = new If(new IsNaN(item, type), [new Return(item)], []);
            state.Body.Add(new If(new Unary(UnaryOp.Not, new LocalRef(found)), [replace, new Assign(found, new BoolConst(true)), stopAtNaN], [new If(better, [replace], [stopAtNaN])]));
        }
        return Plain(type, new If(new Unary(UnaryOp.Not, new LocalRef(found)), [new Throw(ThrowKind.NoElements, null)], []), new Return(new LocalRef(value)));
    }

    // MinInteger, MinFloat and the decimal forms over `T?` (Min.cs, Max.cs): the items with no value are skipped, the first item with a value starts the value (kept both as the nullable and as its value), and no value at all gives null.
    private static ProducerFold.Tail NullableExtreme(ProducerFold.FoldState state, ConsumeExtreme consume)
    {
        var type = state.CurrentType;
        var under = Under(type);
        var found = state.Builder.NewLocal("found", BoolType);
        var value = state.Builder.NewLocal("value", type);
        var valueVal = state.Builder.NewLocal("valueVal", under);
        state.Before.Add(state.Builder.DeclareLocal(found, new BoolConst(false)));
        state.Before.Add(state.Builder.DeclareLocal(value, new NullConst()));
        state.Before.Add(state.Builder.DeclareLocal(valueVal, new DefaultOf(under)));
        var item = state.Current;
        var x = Value(item, type);
        Expr has = new HasValue(item);
        Stmt replace = new Assign(value, item);
        Stmt replaceVal = new Assign(valueVal, x);
        var better = new Binary(consume.Max ? BinaryOp.Greater : BinaryOp.Less, x, new LocalRef(valueVal));
        Stmt start = new If(has, [replace, replaceVal, new Assign(found, new BoolConst(true))], []);
        if (consume.Floating && !consume.Max)
            start = new If(has, [replace, replaceVal, new Assign(found, new BoolConst(true)), new If(new IsNaN(new LocalRef(valueVal), under), [new Return(new LocalRef(value))], [])], []);
        Stmt later;
        if (!consume.Floating) later = new If(new Binary(BinaryOp.And, has, better), [replaceVal, replace], []);
        else if (consume.Max) later = new If(new IsNaN(new LocalRef(valueVal), under), [new If(has, [replace, replaceVal], [])], [new If(new Binary(BinaryOp.And, has, better), [replaceVal, replace], [])]);
        else later = new If(has, [new If(better, [replaceVal, replace], [new If(new IsNaN(x, under), [new Return(item)], [])])], []);
        state.Body.Add(new If(new Unary(UnaryOp.Not, new LocalRef(found)), [start], [later]));
        return Plain(type, new Return(new LocalRef(value)));
    }

    // Single.cs, `TryGetSingle`: the first item (that passes the predicate, if there is one) is the result, a second one throws as soon as it arrives; none is the exception of the form, or the default of the OrDefault forms.
    private static ProducerFold.Tail Single(ProducerFold.FoldState state, ConsumeSingle consume)
    {
        var type = state.CurrentType;
        var found = state.Builder.NewLocal("found", BoolType);
        var result = state.Builder.NewLocal("result", type);
        state.Before.Add(state.Builder.DeclareLocal(found, new BoolConst(false)));
        state.Before.Add(state.Builder.DeclareLocal(result, new DefaultOf(type)));
        state.Body.Add(new If(new LocalRef(found), [new Throw(consume.More, null)], []));
        state.Body.Add(new Assign(result, state.Current));
        state.Body.Add(new Assign(found, new BoolConst(true)));
        Stmt missing = consume.OrDefault ? new Return(consume.Default ?? new DefaultOf(type)) : new Throw(consume.Missing, null);
        return Plain(type, new If(new Unary(UnaryOp.Not, new LocalRef(found)), [missing], []), new Return(new LocalRef(result)));
    }

    private static TypeRef ComparerType(TypeRef type) => new("global::System.Collections.Generic.IComparer<" + type.Display + ">");

    private static Expr Ordered(bool max, Expr comparison) => new Binary(max ? BinaryOp.Greater : BinaryOp.Less, comparison, new IntConst(0));

    // Min.cs and Max.cs, `Min<TSource>(source[, comparer])` and `Min<TSource, TResult>(source, selector)`: `comparer ??= Comparer<T>.Default`; a type that accepts null skips the null items (the value stays null when there is none), another throws for no items.
    private static ProducerFold.Tail GenericExtreme(ProducerFold.FoldState state, ConsumeGenericExtreme consume)
    {
        var type = consume.Type;
        var comparer = state.Builder.NewLocal("comparer", ComparerType(type));
        var found = state.Builder.NewLocal("found", BoolType);
        var value = state.Builder.NewLocal("value", type);
        state.Before.Add(state.Builder.DeclareLocal(comparer, new ComparerOr(type, consume.Comparer)));
        state.Before.Add(state.Builder.DeclareLocal(found, new BoolConst(false)));
        state.Before.Add(state.Builder.DeclareLocal(value, new DefaultOf(type)));
        var item = state.Current;
        Stmt replace = new Assign(value, item);
        var better = Ordered(consume.Max, new CompareBy(new LocalRef(comparer), item, new LocalRef(value)));
        if (consume.AcceptsNull)
        {
            state.Body.Add(new If(new Unary(UnaryOp.Not, new LocalRef(found)),
                [new If(new IsNull(item, Negated: true), [replace, new Assign(found, new BoolConst(true))], [])],
                [new If(new Binary(BinaryOp.And, new IsNull(item, Negated: true), better), [replace], [])]));
            return Plain(type, new Return(new LocalRef(value)));
        }
        state.Body.Add(new If(new Unary(UnaryOp.Not, new LocalRef(found)), [replace, new Assign(found, new BoolConst(true))], [new If(better, [replace], [])]));
        return Plain(type, new If(new Unary(UnaryOp.Not, new LocalRef(found)), [new Throw(ThrowKind.NoElements, null)], []), new Return(new LocalRef(value)));
    }

    // Min.cs and Max.cs, `MinBy` and `MaxBy`: the key of each item is selected once; with a key type that accepts null the items with a null key are skipped, and when every key is null the first item is the result (`firstValue`).
    private static ProducerFold.Tail ExtremeBy(ProducerFold.FoldState state, ConsumeExtremeBy consume)
    {
        var comparer = state.Builder.NewLocal("comparer", ComparerType(consume.Key));
        var started = state.Builder.NewLocal("started", BoolType);
        var value = state.Builder.NewLocal("value", consume.Element);
        var key = state.Builder.NewLocal("key", consume.Key);
        var firstValue = state.Builder.NewLocal("firstValue", consume.Element);
        state.Before.Add(state.Builder.DeclareLocal(comparer, new ComparerOr(consume.Key, consume.Comparer)));
        state.Before.Add(state.Builder.DeclareLocal(started, new BoolConst(false)));
        state.Before.Add(state.Builder.DeclareLocal(value, new DefaultOf(consume.Element)));
        state.Before.Add(state.Builder.DeclareLocal(key, new DefaultOf(consume.Key)));
        if (consume.KeyAcceptsNull) state.Before.Add(state.Builder.DeclareLocal(firstValue, new DefaultOf(consume.Element)));
        var item = state.Current;
        var next = state.Builder.NewLocal("nextKey", consume.Key);
        state.Body.Add(state.Builder.DeclareLocal(next, new CallSlot(consume.KeySelector, [item])));
        Stmt replace = new Assign(value, item);
        Stmt rekey = new Assign(key, new LocalRef(next));
        var better = Ordered(consume.Max, new CompareBy(new LocalRef(comparer), new LocalRef(next), new LocalRef(key)));
        Stmt start = new Assign(started, new BoolConst(true));
        if (consume.KeyAcceptsNull)
            state.Body.Add(new If(new Unary(UnaryOp.Not, new LocalRef(started)),
                [start, replace, rekey, new Assign(firstValue, item)],
                [new If(new IsNull(new LocalRef(key)),
                    [replace, rekey],
                    [new If(new Binary(BinaryOp.And, new IsNull(new LocalRef(next), Negated: true), better), [rekey, replace], [])])]));
        else
            state.Body.Add(new If(new Unary(UnaryOp.Not, new LocalRef(started)), [start, replace, rekey], [new If(better, [rekey, replace], [])]));
        Stmt none = consume.ElementAcceptsNull ? new Return(new DefaultOf(consume.Element)) : new Throw(ThrowKind.NoElements, null);
        var after = new List<Stmt> { new If(new Unary(UnaryOp.Not, new LocalRef(started)), [none], []) };
        if (consume.KeyAcceptsNull) after.Add(new If(new IsNull(new LocalRef(key)), [new Return(new LocalRef(firstValue))], []));
        after.Add(new Return(new LocalRef(value)));
        return Plain(consume.Element, [.. after]);
    }

    // ToCollection.cs `ToHashSet`: `new HashSet<T>(source, comparer)` adds the items of the source in order (UnionWith: a foreach over the source and an add of each item, the duplicates dropped by the set's own comparer calls).
    private static ProducerFold.Tail ToHashSet(ProducerFold.FoldState state, ConsumeToHashSet consume)
    {
        var set = state.Builder.NewLocal("set", new TypeRef("global::System.Collections.Generic.HashSet<" + consume.Element.Display + ">"));
        state.Before.Add(state.Builder.DeclareLocal(set, new NewHashSet(consume.Element, consume.Comparer)));
        state.Body.Add(new SetAdd(set, state.Current));
        // The constructor trims a set that holds far fewer items than its capacity (`_entries.Length / _count > ShrinkThreshold`, the threshold is 3), which the capacity of the result shows.
        var count = new ReadCount(new LocalRef(set), SourceKind.List);
        var sparse = new Binary(BinaryOp.And, new Binary(BinaryOp.Greater, count, new IntConst(0)), new Binary(BinaryOp.Greater, new Binary(BinaryOp.Divide, new SetCapacity(set), count), new IntConst(3)));
        return Plain(new TypeRef("global::System.Collections.Generic.HashSet<" + consume.Element.Display + ">"), new If(sparse, [new SetTrim(set)], []), new Return(new LocalRef(set)));
    }

    // ToCollection.cs `ToDictionary`: the capacity is the count that `TryGetNonEnumeratedCount` gives without enumerating (none: 0), and a count of zero answers an empty dictionary without enumerating at all; then `d.Add(keySelector(item), elementSelector(item))`.
    private static ProducerFold.Tail ToDictionary(ProducerFold.FoldState state, ConsumeToDictionary consume)
    {
        var type = new TypeRef($"global::System.Collections.Generic.Dictionary<{consume.Key.Display}, {consume.Value.Display}>");
        var prologue = new List<Stmt>();
        Expr? capacity = null;
        if (consume.EmptyCount != null)
        {
            var count = state.Builder.NewLocal("capacity", IntType);
            prologue.Add(state.Builder.DeclareLocal(count, consume.EmptyCount));
            prologue.Add(new If(new Binary(BinaryOp.Equal, new LocalRef(count), new IntConst(0)), [new Return(new NewDictionary(consume.Key, consume.Value, null, consume.Comparer))], []));
            capacity = consume.CountMayBeAbsent ? new Conditional(new Binary(BinaryOp.Less, new LocalRef(count), new IntConst(0)), new IntConst(0), new LocalRef(count)) : new LocalRef(count);
        }
        var dictionary = state.Builder.NewLocal("dictionary", type);
        state.Before.Add(state.Builder.DeclareLocal(dictionary, new NewDictionary(consume.Key, consume.Value, capacity, consume.Comparer)));
        var key = new CallSlot(consume.KeySelector, [state.Current]);
        Expr value = consume.ElementSelector is { } element ? new CallSlot(element, [state.Current]) : state.Current;
        state.Body.Add(new DictionaryAdd(dictionary, key, value));
        return new([.. prologue], [new Return(new LocalRef(dictionary))], [], type);
    }

    // Aggregate.cs: the seed (or the first item) is the result, `result = func(result, item)` for each item, then the result selector on the result.
    private static ProducerFold.Tail Aggregate(ProducerFold.FoldState state, ConsumeAggregate consume)
    {
        var result = state.Builder.NewLocal("result", consume.Accumulator);
        state.Before.Add(state.Builder.DeclareLocal(result, consume.Seed ?? new DefaultOf(consume.Accumulator)));
        Stmt fold = new Assign(result, new CallSlot(consume.Func, [new LocalRef(result), state.Current]));
        if (consume.Seed != null)
        {
            state.Body.Add(fold);
            Expr done = new LocalRef(result);
            if (consume.ResultSelector is { } selector) done = new CallSlot(selector, [done]);
            return Plain(consume.Result, new Return(done));
        }
        var found = state.Builder.NewLocal("found", BoolType);
        state.Before.Add(state.Builder.DeclareLocal(found, new BoolConst(false)));
        state.Body.Add(new If(new Unary(UnaryOp.Not, new LocalRef(found)), [new Assign(result, state.Current), new Assign(found, new BoolConst(true))], [fold]));
        return Plain(consume.Result, new If(new Unary(UnaryOp.Not, new LocalRef(found)), [new Throw(ThrowKind.NoElements, null)], []), new Return(new LocalRef(result)));
    }

    // The items that reach the consumer are those the predicate rejects (the filter is negated): the first one answers false.
    private static ProducerFold.Tail All(ProducerFold.FoldState state)
    {
        state.Body.Add(new Return(new BoolConst(false)));
        return Plain(BoolType, new Return(new BoolConst(true)));
    }

    private static ProducerFold.Tail First(ProducerFold.FoldState state, ConsumeFirst first)
    {
        state.Body.Add(new Return(state.Current));
        return Plain(state.CurrentType, Missing(state.CurrentType, first.OrDefault, first.Missing, null));
    }

    private static Stmt Missing(TypeRef type, bool orDefault, ThrowKind kind, string? parameter) =>
        orDefault ? new Return(new DefaultOf(type)) : new Throw(kind, parameter);

    // The result of the maps that follow the scan: inner first, as a combined selector calls them.
    private static (Expr Value, TypeRef Type) Then(ProducerFold.FoldState state, Expr value, ImmutableArray<SlotId> maps, TypeRef? output)
    {
        if (maps.IsDefaultOrEmpty) return (value, state.CurrentType);
        foreach (var slot in maps) value = new CallSlot(slot, [value]);
        return (value, output ?? throw new ArgumentException("a consumer that maps after the scan names the type it returns"));
    }

    private static ProducerFold.Tail Last(ProducerFold.FoldState state, ConsumeLast consume)
    {
        var found = state.Builder.NewLocal("found", BoolType);
        var last = state.Builder.NewLocal("last", state.CurrentType);
        state.Before.Add(state.Builder.DeclareLocal(found, new BoolConst(false)));
        state.Before.Add(state.Builder.DeclareLocal(last, new DefaultOf(state.CurrentType)));
        state.Body.Add(new Assign(last, state.Current));
        state.Body.Add(new Assign(found, new BoolConst(true)));
        var (value, type) = Then(state, new LocalRef(last), consume.ThenMap, consume.Output);
        Stmt missing = Missing(type, consume.OrDefault, consume.Missing, null);
        return Plain(type, new If(new LocalRef(found), [new Return(value)], []), missing);
    }

    private static ProducerFold.Tail ElementAt(ProducerFold.FoldState state, ConsumeElementAt consume)
    {
        var index = consume.Counter ?? state.Builder.NewLocal("index", IntType);
        if (consume.Counter == null) state.Before.Add(state.Builder.DeclareLocal(index, consume.Index));
        var open = new Binary(BinaryOp.GreaterOrEqual, new LocalRef(index), new IntConst(0));
        state.Guard = state.Guard == null ? open : new Binary(BinaryOp.And, state.Guard, open);
        var (value, type) = Then(state, state.Current, consume.ThenMap, consume.Output);
        state.Body.Add(new If(new Binary(BinaryOp.Equal, new LocalRef(index), new IntConst(0)), [new Return(value)], []));
        state.Body.Add(new Assign(index, new Binary(BinaryOp.Subtract, new LocalRef(index), new IntConst(1))));
        return Plain(type, Missing(type, consume.OrDefault, ThrowKind.ArgumentOutOfRange, "index"));
    }

    private static ProducerFold.Tail Contains(ProducerFold.FoldState state, ConsumeContains consume)
    {
        if (consume.WhenEmpty is { } whenEmpty)
        {
            var seen = state.Builder.NewLocal("seen", BoolType);
            state.Before.Add(state.Builder.DeclareLocal(seen, new BoolConst(false)));
            state.Body.Add(new Assign(seen, new BoolConst(true)));
            state.Body.Add(new If(new EqDefault(state.CurrentType, state.Current, consume.Value), [new Return(new BoolConst(true))], []));
            return Plain(BoolType, new If(new Unary(UnaryOp.Not, new LocalRef(seen)), [new Return(new EqDefault(state.CurrentType, consume.Value, whenEmpty))], []), new Return(new BoolConst(false)));
        }
        state.Body.Add(new If(new EqDefault(state.CurrentType, state.Current, consume.Value), [new Return(new BoolConst(true))], []));
        return Plain(BoolType, new Return(new BoolConst(false)));
    }

    // A builder declared before the try block, so that its finally block can give the buffer back however the loop is left.
    private static ProducerFold.Tail Fill(ProducerFold.FoldState state, ConsumeFill fill)
    {
        state.Body.Add(fill.Kind == SourceKind.Array ? new WriteAt(new LocalRef(fill.Target), new LocalRef(fill.Index), state.Current, SourceKind.Array) : new ListWriteAt(fill.Target, new LocalRef(fill.Index), state.Current));
        state.Body.Add(new Assign(fill.Index, new Binary(BinaryOp.Add, new LocalRef(fill.Index), new IntConst(1))));
        return Plain(fill.Target.Type);
    }

    private static ProducerFold.Tail AddTo(ProducerFold.FoldState state, ConsumeAddTo add)
    {
        state.Body.Add(new ListAdd(add.List, state.Current));
        return Plain(add.List.Type);
    }

    private static ProducerFold.Tail ToCollection(ProducerFold.FoldState state, bool array, Expr? extra)
    {
        var element = state.CurrentType;
        var builder = state.Builder.NewLocal("builder", new TypeRef(RuntimeNames.ArrayBuilderOf(element.Display)));
        var prologue = state.Builder.DeclareLocal(builder, new NewBuilder(element));
        state.Body.Add(new BuilderAdd(builder, state.Current));
        Expr result = array ? new BuilderToArray(builder, extra) : new BuilderToList(builder);
        state.Builder.Require(RuntimeNames.ArrayBuilderKind);
        var returns = new TypeRef(array ? element.Display + "[]" : RuntimeNames.ListOf(element.Display));
        return new([prologue], [new Return(result)], [new BuilderDispose(builder)], returns);
    }
}
