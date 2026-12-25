using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// First or last of the ordered elements by one walk of the source, as the overrides of System.Linq's iterators do.
internal static class OrderedScan
{
    private const string Seen = "seen";

    private const string Best = "best";

    private const string Kept = "last";

    private const string Key = "key";

    private const string Order = "told";

    // Cached is the form of CachingComparer, which a second key and a predicate are read with.
    public static IEnumerable<CsStatement> Over(
        OrderedBody body,
        bool last,
        CsExpression? predicate,
        Func<CsExpression, IEnumerable<CsStatement>> found)
    {
        if (body.Stable && body.Plan.First == 0 && predicate is null)
        {
            return Extreme(body, last, found);
        }

        var cached = predicate is not null || body.Plan.Levels.Count > 1;
        var walk = OrderedSource.Enumerated(body.Plan, current =>
        [
            .. Passed(predicate, current),
            Step(body, last, cached, Cs.Id(current)),
        ]);
        return [.. Declared(body), walk, Cs.If(Cs.Id(Seen), Cs.Body([.. found(Cs.Id(Best))]))];
    }

    // The last element of a whole buffer, read with the caching comparer.
    public static IEnumerable<CsStatement> OfBuffer(
        OrderedBody body,
        Func<CsExpression, IEnumerable<CsStatement>> found)
    {
        var at = Cs.Id("at");
        var read = Cs.Local(
            body.Plan.Element, FusedLoop.Item, NodeFactory.Index(Cs.Id(OrderedSource.Buffer), at));
        var loop = OrderedSource.Counted(
            "at", Cs.Id(OrderedSource.Count), [read, Step(body, true, true, Cs.Id(FusedLoop.Item))]);
        return [.. Declared(body), loop, .. found(Cs.Id(Best))];
    }

    private static IEnumerable<CsStatement> Passed(CsExpression? predicate, string current) => predicate is null
        ? []
        : [Cs.If(Cs.Unary(CsOperator.Not, predicate.Call(Cs.Id(current))), Cs.Body(Cs.Continue()))];

    private static IEnumerable<CsStatement> Declared(OrderedBody body)
    {
        var none = NodeFactory.NullForgiving(NodeFactory.Default());
        yield return Cs.Var(Seen, Cs.Literal(false));
        yield return Cs.Local(body.Plan.Element, Best, none);
        for (var at = 0; at < body.Plan.Levels.Count; at++)
        {
            yield return Cs.Local(body.Plan.Levels[at].Type, Kept + at, none);
        }
    }

    private static CsStatement Step(OrderedBody body, bool last, bool cached, CsExpression current)
    {
        CsStatement[] first =
        [
            Cs.Statement(Cs.Assign(Cs.Id(Seen), Cs.Literal(true))),
            Cs.Statement(Cs.Assign(Cs.Id(Best), current)),
            .. Cached(body, 0, current),
        ];
        var next = cached ? Level(body, last, 0, current) : Single(body, last, current);
        return Cs.If(Cs.Unary(CsOperator.Not, Cs.Id(Seen)), Cs.Body(first), Cs.Block(next));
    }

    private static IEnumerable<CsStatement> Cached(OrderedBody body, int from, CsExpression current) =>
        Enumerable.Range(from, body.Plan.Levels.Count - from).Select(at => Cs.Statement(
            Cs.Assign(Cs.Id(Kept + at), body.Key(body.Plan.Levels[at], current))));

    // The override for one key: the new key stands first in the comparison in both directions.
    private static CsStatement[] Single(OrderedBody body, bool last, CsExpression current)
    {
        var level = body.Plan.Levels[0];
        var key = Cs.Id(Key + 0);
        var order = Cs.Id(Order + 0);
        var taken = (level.Descending, last) switch
        {
            (false, false) => CsOperator.LessThan,
            (true, false) => CsOperator.GreaterThan,
            (false, true) => CsOperator.GreaterThanOrEqual,
            _ => CsOperator.LessThanOrEqual,
        };
        return
        [
            Cs.Var(Key + 0, body.Key(level, current)),
            Cs.Var(Order + 0, Compared(body, 0, key, Cs.Id(Kept + 0))),
            Cs.If(
                Cs.Binary(taken, order, Cs.Literal(0)),
                Cs.Body(
                    Cs.Statement(Cs.Assign(Cs.Id(Kept + 0), key)),
                    Cs.Statement(Cs.Assign(Cs.Id(Best), current)))),
        ];
    }

    // CachingComparerWithChild: a tie asks the next key, and a taken element renews the keys below the one that told.
    private static CsStatement[] Level(OrderedBody body, bool last, int at, CsExpression current)
    {
        var level = body.Plan.Levels[at];
        var key = Cs.Id(Key + at);
        var order = Cs.Id(Order + at);
        var kept = Cs.Id(Kept + at);
        var compared = level.Descending ? Compared(body, at, kept, key) : Compared(body, at, key, kept);
        var taken = Cs.If(
            Cs.Binary(last ? CsOperator.GreaterThanOrEqual : CsOperator.LessThan, order, Cs.Literal(0)),
            Cs.Body(
            [
                Cs.Statement(Cs.Assign(kept, key)),
                .. Cached(body, at + 1, current),
                Cs.Statement(Cs.Assign(Cs.Id(Best), current)),
            ]));
        var deeper = at + 1 < body.Plan.Levels.Count;
        return
        [
            Cs.Var(Key + at, body.Key(level, current)),
            Cs.Var(Order + at, compared),
            deeper
                ? Cs.If(
                    Cs.Binary(CsOperator.Equal, order, Cs.Literal(0)),
                    Cs.Body(Level(body, last, at + 1, current)),
                    Cs.Block([taken]))
                : taken,
        ];
    }

    private static CsExpression Compared(OrderedBody body, int at, CsExpression left, CsExpression right)
    {
        var level = body.Plan.Levels[at];
        var comparer = body.Stable || level.Given is null
            ? OrderingType.Default(level.Type)
            : Cs.Id(OrderingType.By(at));
        return comparer.Member("Compare").Call(left, right);
    }

    // Over a bare array or list System.Linq asks Min or Max for an element type whose equal values are alike.
    private static IEnumerable<CsStatement> Extreme(
        OrderedBody body,
        bool last,
        Func<CsExpression, IEnumerable<CsStatement>> found)
    {
        var method = body.Plan.Levels[0].Descending == last ? "Min" : "Max";
        var call = NodeFactory.Generic("global::System.Linq.Enumerable", method, body.Plan.Element)
            .Call(Cs.Id(ChainShape.ItemsName));
        var any = Cs.Binary(CsOperator.NotEqual, body.Plan.RootSize, Cs.Literal(0));
        return [Cs.If(any, Cs.Body([.. found(call)]))];
    }
}
