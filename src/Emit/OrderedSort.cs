using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The sort over a collected buffer, in the order System.Linq does it: comparers, keys level by level, map, sort.
internal static class OrderedSort
{
    public const string Sorter = "sorting";

    public const string Map = "map";

    private const string Position = "position";

    private const string Packed = "packed";

    private const string Key = "key";

    private const string Rank = "rank";

    private const string High = "high";

    public static CsExpression Room(string field, CsExpression length) => Cs.Id(OrderingType.Name)
        .Member(OrderingType.Room).Call(NodeFactory.Ref(Cs.Id(Sorter).Member(field)), length);

    // A block around a sorter, which goes back to be kept on every way out.
    public static CsStatement Sorting(IEnumerable<CsStatement> inside)
    {
        var total = Cs.Id(OrderedSource.Count);
        var given = Cs.Id(OrderingType.Name).Member(OrderingType.Return).Call(Cs.Id(Sorter), total);
        return Cs.Block(
        [
            Cs.Var(OrderedSource.Count, Cs.Literal(0)),
            Cs.Var(Sorter, Cs.Id(OrderingType.Name).Member(OrderingType.Take).Call()),
            Cs.Try(Cs.Body([.. inside]), null, Cs.Body(Cs.Statement(given))),
        ]);
    }

    public static IEnumerable<CsStatement> Collected(OrderedPlan plan) =>
        OrderedSource.Collected(plan, length => Room(OrderingType.Items, length));

    // For text System.Linq's sorter puts the current culture in the place of the default comparer.
    private static CsExpression Sorting(OrderedLevel level, int at)
    {
        var culture = NodeFactory.TypeReference(Cs.Type("global::System.StringComparer")).Member("CurrentCulture");
        if (level.Given is null)
        {
            return culture;
        }

        var by = Cs.Id(OrderingType.By(at));
        if (!level.IsText)
        {
            return by;
        }

        var given = NodeFactory.TypeReference(Cs.Type("object")).Member("ReferenceEquals")
            .Call(by, OrderingType.Default(level.Type));
        return NodeFactory.Conditional(given, culture, by);
    }

    public static IEnumerable<CsStatement> Prepared(OrderedBody body)
    {
        var levels = body.Plan.Levels;
        for (var at = 0; at < levels.Count; at++)
        {
            if (OrderingType.Holds(levels[at]))
            {
                var held = Cs.Id(Sorter).Member(OrderingType.Comparer(at));
                yield return Cs.Statement(Cs.Assign(held, Sorting(levels[at], at)));
            }
        }

        for (var at = 0; at < levels.Count; at++)
        {
            foreach (var statement in Keyed(body, at))
            {
                yield return statement;
            }
        }

        var total = Cs.Id(OrderedSource.Count);
        var position = Cs.Id(Position);
        yield return Cs.Var(Map, Room(OrderingType.Map, total));
        yield return OrderedSource.Counted(
            Position, total, [Cs.Statement(Cs.Assign(NodeFactory.Index(Cs.Id(Map), position), position))]);
    }

    // The whole buffer in order: a stable element type in place, any other through the map.
    public static IEnumerable<CsStatement> Whole(OrderedBody body)
    {
        var total = Cs.Id(OrderedSource.Count);
        if (body.Stable)
        {
            var span = NodeFactory.New(
                Cs.Generic("global::System.Span", body.Plan.Element),
                Cs.Id(OrderedSource.Buffer),
                Cs.Literal(0),
                total);
            foreach (var statement in Alike(span, body.Plan.Levels[0].Descending))
            {
                yield return statement;
            }

            yield break;
        }

        if (body.Plan.Packed)
        {
            foreach (var statement in Packing(body))
            {
                yield return statement;
            }

            yield break;
        }

        foreach (var statement in Prepared(body))
        {
            yield return statement;
        }

        var map = NodeFactory.New(
            Cs.Generic("global::System.Span", Cs.Type("int")), Cs.Id(Map), Cs.Literal(0), total);
        yield return Cs.Statement(Spans("Sort", map, Cs.Id(Sorter).Member(OrderingType.Sorting).Call()));
    }

    // Equal values of such an element type are alike: the order by value, turned round for descending, is the order.
    public static IEnumerable<CsStatement> Alike(CsExpression span, bool descending)
    {
        yield return Cs.Statement(Spans("Sort", span));
        if (descending)
        {
            yield return Cs.Statement(Spans("Reverse", span));
        }
    }

    // Extension methods by their class, so no method of a consumer's can take their place.
    private static CsExpression Spans(string method, params CsExpression[] arguments) => NodeFactory
        .TypeReference(Cs.Type("global::System.MemoryExtensions"))
        .Member(method)
        .Call(arguments);

    // The ranks of the buffer the body asks, sorted as the walk of System.Linq's iterator sorts them, and each in turn.
    public static CsStatement Sorted(OrderedBody body, Func<CsExpression, IEnumerable<CsStatement>> each)
    {
        var total = Cs.Id(OrderedSource.Count);
        if (!body.Windowed)
        {
            var whole = OrderedSource.Counted(Rank, total, each(Cs.Id(Rank)));
            return Cs.If(Cs.Binary(CsOperator.GreaterThan, total, Cs.Literal(0)), Cs.Body([.. Whole(body), whole]));
        }

        var lower = Cs.Id(OrderedWindow.Lower);
        var past = Arithmetic.Sum(Cs.Id(OrderedWindow.Top), Cs.Literal(1));
        var range = OrderedSource.Ranged(Rank, lower, past, each(Cs.Id(Rank)));
        return Cs.If(
            Cs.Binary(CsOperator.GreaterThan, total, lower),
            Cs.Body([OrderedWindow.Last(total), .. Ranging(body), range]));
    }

    // One rank by Min or a quick-select, more of them by the partial quicksort of System.Linq's sorter.
    public static IEnumerable<CsStatement> Ranging(OrderedBody body)
    {
        foreach (var statement in Prepared(body))
        {
            yield return statement;
        }

        var total = Cs.Id(OrderedSource.Count);
        var lower = Cs.Id(OrderedWindow.Lower);
        var top = Cs.Id(OrderedWindow.Top);
        var last = Arithmetic.Difference(total, Cs.Literal(1));
        var partial = Cs.Id(Sorter).Member(OrderingType.Partial).Call(Cs.Literal(0), last, lower, top, total);
        yield return Cs.If(
            Cs.Binary(CsOperator.Equal, lower, top),
            Cs.Body(Cs.Statement(Cs.Assign(NodeFactory.Index(Cs.Id(Map), lower), Single(lower)))),
            Cs.Block([Cs.Statement(partial)]));
    }

    // The map entry of one rank: Min for the first, else QuickSelect.
    public static CsExpression Single(CsExpression rank)
    {
        var total = Cs.Id(OrderedSource.Count);
        var sorter = Cs.Id(Sorter);
        return NodeFactory.Conditional(
            Cs.Binary(CsOperator.Equal, rank, Cs.Literal(0)),
            sorter.Member(OrderingType.Smallest).Call(total),
            sorter.Member(OrderingType.Selected).Call(Arithmetic.Difference(total, Cs.Literal(1)), rank));
    }

    // The element of a rank once the buffer is in order.
    public static CsExpression At(OrderedBody body, CsExpression rank) => NodeFactory.Index(
        Cs.Id(OrderedSource.Buffer),
        body.Stable ? rank
        : body.Plan.Packed && !body.Windowed ? NodeFactory.Unchecked(
            NodeFactory.Cast(Cs.Type("int"), NodeFactory.Index(Cs.Id(Packed), rank)))
        : NodeFactory.Index(Cs.Id(Map), rank));

    // The keys in source order, each as the high half of a number whose low half is its index: the default sort of
    // those numbers is the order of System.Linq's comparison, and calls no delegate.
    private static IEnumerable<CsStatement> Packing(OrderedBody body)
    {
        var level = body.Plan.Levels[0];
        var total = Cs.Id(OrderedSource.Count);
        var position = Cs.Id(Position);
        var key = Cs.Id(Key);
        var word = Cs.Type(level.Bits == 8 ? "byte" : level.Bits == 16 ? "ushort" : "uint");
        var bits = NodeFactory.TypeReference(Cs.Type("global::System.Runtime.CompilerServices.Unsafe"))
            .Member("As") with
        { TypeArguments = new Values<CsType>([level.Type, word]) };
        var mask = Cs.Id(OrderingType.Name).Member(OrderingType.Mask);
        var high = NodeFactory.Cast(
            Cs.Type("ulong"), Cs.Binary(CsOperator.ExclusiveOr, bits.Call(NodeFactory.Ref(key)), mask));
        var packed = Cs.Binary(
            CsOperator.BitwiseOr,
            Cs.Binary(CsOperator.LeftShift, Cs.Id(High), Cs.Literal(32)),
            NodeFactory.Unsigned(position));
        yield return Cs.Var(Packed, Room(OrderingType.Packed, total));
        yield return OrderedSource.Counted(
            Position,
            total,
            [
                Cs.Var(Key, body.Key(level, NodeFactory.Index(Cs.Id(OrderedSource.Buffer), position))),
                Cs.Var(High, high),
                Cs.Statement(Cs.Assign(NodeFactory.Index(Cs.Id(Packed), position), packed)),
            ]);
        yield return Cs.Statement(Spans("Sort", NodeFactory.New(
            Cs.Generic("global::System.Span", Cs.Type("ulong")), Cs.Id(Packed), Cs.Literal(0), total)));
    }

    private static IEnumerable<CsStatement> Keyed(OrderedBody body, int at)
    {
        var level = body.Plan.Levels[at];
        var buffer = Cs.Id(OrderedSource.Buffer);
        if (level.Identity)
        {
            yield return Cs.Statement(Cs.Assign(Cs.Id(Sorter).Member(OrderingType.Keys(at)), buffer));
            yield break;
        }

        var keys = Cs.Id(OrderingType.Keys(at));
        var position = Cs.Id(Position);
        var total = Cs.Id(OrderedSource.Count);
        yield return Cs.Var(OrderingType.Keys(at), Room(OrderingType.Keys(at), total));
        var key = body.Key(level, NodeFactory.Index(buffer, position));
        yield return OrderedSource.Counted(
            Position, total, [Cs.Statement(Cs.Assign(NodeFactory.Index(keys, position), key))]);
    }
}
