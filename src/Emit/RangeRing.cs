using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A range from the end without a count: its start reads the whole source first, its end alone holds elements back.
internal static class RangeRing
{
    private const string Ring = "ring";
    private const string Limit = "limit";
    private const string Before = "before";
    private const string Feed = "feed";
    private const string At = "at";

    public static IEnumerable<CsStatement> Over(
        ChainShape shape,
        List<CsStatement> body,
        CsStatement? ending = null)
    {
        if (shape.Fed is not { } fed)
        {
            return Guarded(shape, shape.Rings, FusedLoop.Sourced(shape, body, ending));
        }

        var source = shape.Before(fed);
        var rest = shape.After(fed);
        var first = new List<CsStatement>();
        var kept = FusedLoop.Between(source, 0..fed, FusedLoop.Item, false, first);
        first.Add(Cs.Statement(Named(Ring, fed).Member(RangeRingType.Keep).Call(Cs.Id(kept), Named(Limit, fed))));
        return Guarded(
            shape,
            [fed, .. rest.Rings],
            [
                .. Over(source, first),
                NodeFactory.Int(Feed + fed, Named(Ring, fed).Member(RangeRingType.Feed).Call(Cs.Id(shape.Local(fed)))),
                .. FusedLoop.Counted(rest),
                Fed(shape, fed, SkipTakeLoop.Left(rest), body),
            ]);
    }

    public static string Behind(ChainShape shape, int link, string current, List<CsStatement> body)
    {
        if (shape.Form(link) != RangeForm.HoldsBack)
        {
            return current;
        }

        var before = Named(Before, link);
        var value = "value" + link;
        var passed = Named(Ring, link).Member(RangeRingType.Pass).Call(
            Cs.Id(current),
            Named(Limit, link),
            NodeFactory.Out(NodeFactory.Declaration(shape.Element(link + 1), value)));
        body.Add(Cs.If(
            Cs.Binary(CsOperator.NotEqual, before, Cs.Literal(0)),
            Cs.Body(Cs.Statement(Arithmetic.Previous(before)), Cs.Continue())));
        body.Add(Cs.If(Cs.Unary(CsOperator.Not, passed), Cs.Body(Cs.Continue())));
        return value;
    }

    private static CsStatement Fed(ChainShape shape, int link, CsExpression? left, List<CsStatement> body)
    {
        var at = Named(At, link);
        var inside = Cs.Binary(CsOperator.LessThan, at, Named(Feed, link));
        var more = left is null ? inside : Cs.Binary(CsOperator.AndAlso, left, inside);
        var read = Cs.Local(
            shape.Element(link + 1), FusedLoop.Item, Named(Ring, link).Member(RangeRingType.At).Call(at));
        var step = new Values<CsExpression>([Arithmetic.Next(at)]);
        return Cs.For(NodeFactory.Counter(At + link, Cs.Literal(0)), more, step, Cs.Body([read, .. body]));
    }

    private static IEnumerable<CsStatement> Guarded(
        ChainShape shape,
        IReadOnlyList<int> links,
        IEnumerable<CsStatement> loops)
    {
        if (links.Count == 0)
        {
            return loops;
        }

        var released = links.Select(link => Cs.Statement(
            Named(Ring, link).Member(RangeRingType.Release).Call(NodeFactory.Ref(Slot(shape, link)))));
        return
        [
            .. links.SelectMany(link => Opened(shape, link)),
            Cs.Try(Cs.Body([.. loops]), null, Cs.Body([.. released])),
        ];
    }

    private static IEnumerable<CsStatement> Opened(ChainShape shape, int link)
    {
        var range = Cs.Id(shape.Local(link));
        var start = range.Member("Start").Member("Value");
        var taken = Cs.Statement(
            Named(Ring, link).Member(RangeRingType.Take).Call(NodeFactory.Ref(Slot(shape, link))));
        yield return Cs.Local(RangeRingType.Of(shape.Element(link)), Ring + link, NodeFactory.Default());
        if (shape.Form(link) == RangeForm.KeepsLast)
        {
            yield return NodeFactory.Int(Limit + link, start);
            yield return taken;
            yield break;
        }

        yield return NodeFactory.Int(Before + link, start);
        yield return NodeFactory.Int(Limit + link, range.Member("End").Member("Value"));
        yield return Cs.If(
            Cs.Binary(CsOperator.NotEqual, Named(Limit, link), Cs.Literal(0)),
            Cs.Body(taken));
    }

    private static CsExpression Slot(ChainShape shape, int link) => RangeRingType.SlotOf(shape.Element(link), link);

    private static CsExpression Named(string stem, int link) => Cs.Id(stem + link);
}
