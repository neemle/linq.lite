using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// One quiet key: its words move with the map in the sort of the BCL, then each run of equal ones is put in order.
internal static class RunSort
{
    private const string Position = "position";

    private const string Key = "key";

    private const string Bits = "bits";

    private const string Start = "start";

    private const string Next = "next";

    private static readonly CsType Int = Cs.Type("int");

    private static readonly CsType Long = Cs.Type("long");

    private static readonly CsType Word = Cs.Type("ulong");

    public static IEnumerable<CsStatement> Statements(OrderedBody body)
    {
        var level = body.Plan.Levels[0];
        var money = level.Order == SortKey.Money;
        var name = money ? OrderingType.Keys(0) : OrderingType.Words;
        var total = Cs.Id(OrderedSource.Count);
        var position = Cs.Id(Position);
        var keys = Cs.Id(name);
        var map = Cs.Id(OrderedSort.Map);
        yield return Cs.Var(name, OrderedSort.Room(name, total));
        yield return Cs.Var(OrderedSort.Map, OrderedSort.Room(OrderingType.Map, total));
        yield return OrderedSource.Counted(
            Position,
            total,
            [
                Cs.Var(Key, body.Key(level, NodeFactory.Index(Cs.Id(OrderedSource.Buffer), position))),
                .. Stored(level, NodeFactory.Index(keys, position)),
                Cs.Statement(Cs.Assign(NodeFactory.Index(map, position), position)),
            ]);
        yield return Cs.Statement(OrderedSort.Spans(
            "Sort", Sliced(money ? level.Type : Word, keys, Cs.Literal(0), total),
            Sliced(Int, map, Cs.Literal(0), total)));
        foreach (var statement in Runs(keys, map, total))
        {
            yield return statement;
        }
    }

    // The index breaks a tie in both directions, so a run is ascending whichever way the keys go.
    private static IEnumerable<CsStatement> Runs(CsExpression keys, CsExpression map, CsExpression total)
    {
        var start = Cs.Id(Start);
        var next = Cs.Id(Next);
        var length = Arithmetic.Difference(next, start);
        var ended = Cs.Binary(
            CsOperator.OrElse,
            Cs.Binary(CsOperator.Equal, next, total),
            Cs.Binary(CsOperator.NotEqual, NodeFactory.Index(keys, next), NodeFactory.Index(keys, start)));
        var sorted = Cs.Statement(OrderedSort.Spans("Sort", Sliced(Int, map, start, length)));
        yield return Cs.Var(Start, Cs.Literal(0));
        yield return OrderedSource.Ranged(
            Next,
            Cs.Literal(1),
            Arithmetic.Sum(total, Cs.Literal(1)),
            [
                Cs.If(ended, Cs.Body(
                    Cs.If(Cs.Binary(CsOperator.GreaterThan, length, Cs.Literal(1)), Cs.Body(sorted)),
                    Cs.Statement(Cs.Assign(start, next)))),
            ]);
    }

    private static CsExpression Sliced(CsType element, CsExpression array, CsExpression start, CsExpression length) =>
        NodeFactory.New(Cs.Generic("global::System.Span", element), array, start, length);

    private static IEnumerable<CsStatement> Stored(OrderedLevel level, CsExpression slot)
    {
        var key = Cs.Id(Key);
        CsStatement Store(CsExpression value) => Cs.Statement(Cs.Assign(slot, value));
        if (level.Order == SortKey.Money)
        {
            var negated = NodeFactory.TypeReference(Cs.Type("decimal")).Member("Negate").Call(key);
            yield return Store(level.Descending ? negated : key);
        }
        else if (level.Order == SortKey.Real)
        {
            foreach (var statement in Real(level, slot))
            {
                yield return statement;
            }
        }
        else
        {
            yield return Store(NodeFactory.Unchecked(Turned(level, Read(level))));
        }
    }

    private static CsExpression Read(OrderedLevel level)
    {
        var key = Cs.Id(Key);
        if (level.Order is SortKey.Signed or SortKey.Unsigned)
        {
            var bits = NodeFactory.TypeReference(Cs.Type("global::System.Runtime.CompilerServices.Unsafe"))
                .Member("As") with
            { TypeArguments = new Values<CsType>([level.Type, Word]) };
            return bits.Call(NodeFactory.Ref(key));
        }

        var ticks = key.Member(level.Order == SortKey.Offset ? "UtcTicks" : "Ticks");
        return NodeFactory.Unchecked(NodeFactory.Cast(Word, ticks));
    }

    // The word whose unsigned order is the asked one: the sign bit flipped, and every bit for a descending key.
    private static CsExpression Turned(OrderedLevel level, CsExpression word)
    {
        var signed = level.Order is SortKey.Signed or SortKey.Span or SortKey.Real;
        if (!signed && !level.Descending)
        {
            return word;
        }

        var all = NodeFactory.TypeReference(Word).Member("MaxValue");
        CsExpression mask = !signed ? all
            : level.Descending ? Cs.Binary(CsOperator.RightShift, all, Cs.Literal(1))
            : Cs.Binary(CsOperator.LeftShift, NodeFactory.Cast(Word, Cs.Literal(1)), Cs.Literal(63));
        return Cs.Binary(CsOperator.ExclusiveOr, word, mask);
    }

    // As Comparer<double>.Default: every NaN alike and below all, the two zeros alike.
    private static IEnumerable<CsStatement> Real(OrderedLevel level, CsExpression slot)
    {
        var key = Cs.Id(Key);
        var bits = Cs.Id(Bits);
        var sum = Cs.Binary(CsOperator.Add, key, Cs.Literal(0d));
        yield return Cs.Var(Bits, NodeFactory.TypeReference(Cs.Type("global::System.BitConverter"))
            .Member("DoubleToInt64Bits").Call(sum));
        var rest = Cs.Binary(
            CsOperator.BitwiseAnd,
            Cs.Binary(CsOperator.RightShift, bits, Cs.Literal(63)),
            NodeFactory.TypeReference(Long).Member("MaxValue"));
        var number = Turned(level, NodeFactory.Cast(Word, Cs.Binary(CsOperator.ExclusiveOr, bits, rest)));
        var nan = level.Descending
            ? NodeFactory.TypeReference(Word).Member("MaxValue")
            : NodeFactory.Cast(Word, Cs.Literal(0));
        var isNan = NodeFactory.TypeReference(Cs.Type("double")).Member("IsNaN").Call(key);
        yield return Cs.Statement(Cs.Assign(slot, NodeFactory.Unchecked(NodeFactory.Conditional(isNan, nan, number))));
    }
}
