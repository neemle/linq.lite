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
        ConsumeFirst first => First(state, first),
        ConsumeLast last => Last(state, last),
        ConsumeElementAt at => ElementAt(state, at),
        ConsumeContains contains => Contains(state, contains),
        ConsumeToArray => ToCollection(state, array: true),
        ConsumeToList => ToCollection(state, array: false),
        _ => throw new ArgumentException("unknown consumer", nameof(consumer)),
    };

    private static ProducerFold.Tail Plain(TypeRef returns, params Stmt[] after) => new([], [.. after], [], returns);

    private static ProducerFold.Tail Count(ProducerFold.FoldState state, ConsumeCount consume)
    {
        var count = state.Builder.NewLocal("count", IntType);
        state.Before.Add(state.Builder.DeclareLocal(count, new IntConst(0)));
        state.Body.Add(new Assign(count, new Binary(BinaryOp.Add, new LocalRef(count), new IntConst(1), Checked: consume.Checked)));
        return Plain(IntType, new Return(new LocalRef(count)));
    }

    private static ProducerFold.Tail Any(ProducerFold.FoldState state)
    {
        state.Body.Add(new Return(new BoolConst(true)));
        return Plain(BoolType, new Return(new BoolConst(false)));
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
        var index = state.Builder.NewLocal("index", IntType);
        state.Before.Add(state.Builder.DeclareLocal(index, consume.Index));
        var open = new Binary(BinaryOp.GreaterOrEqual, new LocalRef(index), new IntConst(0));
        state.Guard = state.Guard == null ? open : new Binary(BinaryOp.And, state.Guard, open);
        var (value, type) = Then(state, state.Current, consume.ThenMap, consume.Output);
        state.Body.Add(new If(new Binary(BinaryOp.Equal, new LocalRef(index), new IntConst(0)), [new Return(value)], []));
        state.Body.Add(new Assign(index, new Binary(BinaryOp.Subtract, new LocalRef(index), new IntConst(1))));
        return Plain(type, Missing(type, consume.OrDefault, ThrowKind.ArgumentOutOfRange, "index"));
    }

    private static ProducerFold.Tail Contains(ProducerFold.FoldState state, ConsumeContains consume)
    {
        state.Body.Add(new If(new EqDefault(state.CurrentType, state.Current, consume.Value), [new Return(new BoolConst(true))], []));
        return Plain(BoolType, new Return(new BoolConst(false)));
    }

    // A builder declared before the try block, so that its finally block can give the buffer back however the loop is left.
    private static ProducerFold.Tail ToCollection(ProducerFold.FoldState state, bool array)
    {
        var element = state.CurrentType;
        var builder = state.Builder.NewLocal("builder", new TypeRef(RuntimeNames.ArrayBuilderOf(element.Display)));
        var prologue = state.Builder.DeclareLocal(builder, new NewBuilder(element));
        state.Body.Add(new BuilderAdd(builder, state.Current));
        Expr result = array ? new BuilderToArray(builder) : new BuilderToList(builder);
        state.Builder.Require(RuntimeNames.ArrayBuilderKind);
        var returns = new TypeRef(array ? element.Display + "[]" : RuntimeNames.ListOf(element.Display));
        return new([prologue], [new Return(result)], [new BuilderDispose(builder)], returns);
    }
}
