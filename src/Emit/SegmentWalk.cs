using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The only enumeration of a wrapped source: segment by segment, each through the stages after the link it entered at.
internal static class SegmentWalk
{
    private const string OnceName = "once";
    private const string EnumeratorName = "enumerator";
    private const string AtName = "at";

    public static IEnumerable<CsStatement> Over(
        ChainShape shape,
        int end,
        bool discardLast,
        Func<string, IEnumerable<CsStatement>> use,
        Func<string, IEnumerable<CsStatement>>? straight = null,
        Func<int, CsStatement?>? whole = null)
    {
        if (!shape.AsksParts)
        {
            return Fused(shape, end, discardLast, use, whole);
        }

        var walked = Segment.Of(shape.Plan).SelectMany(segment => Of(
            shape,
            segment,
            end,
            discardLast,
            segment.Link is { } link && shape.IsItem(link) ? straight ?? use : use));
        return Counted(shape).Concat(walked);
    }

    // The counters of a skip-take over a wrapper stand ahead of its first part; a walk of single parts declares them.
    public static IEnumerable<CsStatement> Counted(ChainShape shape) =>
        shape.SkipsAWrapper ? FusedLoop.Counted(shape) : [];

    private static IEnumerable<CsStatement> Fused(
        ChainShape shape,
        int end,
        bool discardLast,
        Func<string, IEnumerable<CsStatement>> use,
        Func<int, CsStatement?>? whole)
    {
        var body = new List<CsStatement>();
        var current = FusedLoop.Between(shape, 0..end, FusedLoop.Item, discardLast, body);
        body.AddRange(use(current));
        return FusedLoop.Over(shape, body, whole);
    }

    public static IEnumerable<CsStatement> Of(
        ChainShape shape,
        Segment segment,
        int end,
        bool discardLast,
        Func<string, IEnumerable<CsStatement>> use)
    {
        if (segment.Link is { } item && shape.IsItem(item))
        {
            return !Passes(shape, segment) ? use(shape.Local(item))
                : shape.SkipsAWrapper
                    ? [Once(shape, item, Through(shape, item + 1, end, shape.Local(item), discardLast, use))]
                : [Cs.Block([.. Through(shape, item + 1, end, shape.Local(item), discardLast, use)])];
        }

        var body = new List<CsStatement>();
        var first = segment.Link + 1 ?? 0;
        var current = FusedLoop.Between(shape, first..end, FusedLoop.Item, discardLast, body);
        body.AddRange(use(current));
        return segment.Link is { } link ? [Operand(shape, segment, link, body)] : FusedLoop.Over(shape, body);
    }

    public static bool Passes(ChainShape shape, Segment segment) =>
        shape.SkipsAWrapper
        || TerminalForms.CallsLambda(shape.Plan.Terminal.Kind)
        || Enumerable.Range(0, shape.Stages).Skip(segment.Link + 1 ?? 0).Any(shape.IsDelegate);

    private static List<CsStatement> Through(
        ChainShape shape,
        int from,
        int end,
        string start,
        bool discardLast,
        Func<string, IEnumerable<CsStatement>> use)
    {
        var filter = Enumerable.Range(from, end - from)
            .Where(stage => OperatorTraits.Filters(shape.Plan.Stages[stage].Operator))
            .DefaultIfEmpty(end)
            .First();
        var body = new List<CsStatement>();
        var current = FusedLoop.Between(shape, from..filter, start, discardLast && filter == end, body);
        if (filter == end)
        {
            body.AddRange(use(current));
            return body;
        }

        var passed = Cs.Id(shape.Local(filter)).Call(Cs.Id(current));
        body.Add(Cs.If(passed, Cs.Body([.. Through(shape, filter + 1, end, current, discardLast, use)])));
        return body;
    }

    // An item behind a skip-take stands in a loop of one turn, which a skipped element leaves by continue.
    private static CsStatement Once(ChainShape shape, int link, List<CsStatement> body)
    {
        var name = OnceName + link;
        var once = Cs.Id(name);
        var step = new Values<CsExpression>([Cs.Assign(once, Cs.Literal(false))]);
        var more = SkipTakeLoop.Left(shape, link) is { } left ? Cs.Binary(CsOperator.AndAlso, left, once) : once;
        return Cs.For(Cs.ForVar(name, Cs.Literal(true)), more, step, Cs.Body([.. body]));
    }

    // A part behind a Take is read while elements are left to take: none is read past the last one taken.
    private static CsStatement Limited(ChainShape shape, int link, CsExpression left, List<CsStatement> body)
    {
        var operand = Cs.Id(shape.Local(link));
        if (shape.Plan.Stages[link].OperandRoot == RootKind.List)
        {
            var enumerator = Cs.Id(EnumeratorName + link);
            var read = Cs.Local(shape.Element(link), FusedLoop.Item, enumerator.Member("Current"));
            var more = Cs.Binary(CsOperator.AndAlso, left, enumerator.Member("MoveNext").Call());
            return Cs.Block(
            [
                Cs.Var(EnumeratorName + link, operand.Member("GetEnumerator").Call()),
                Cs.While(more, Cs.Body([read, .. body])),
            ]);
        }

        var at = Cs.Id(AtName + link);
        var inside = Cs.Binary(CsOperator.LessThan, at, operand.Member("Length"));
        var element = Cs.Local(shape.Element(link), FusedLoop.Item, NodeFactory.Index(operand, at));
        var next = new Values<CsExpression>([Cs.PostIncrement(at)]);
        return Cs.For(
            Cs.ForVar(AtName + link, Cs.Literal(0)),
            Cs.Binary(CsOperator.AndAlso, left, inside),
            next,
            Cs.Body([element, .. body]));
    }

    private static CsStatement Operand(ChainShape shape, Segment segment, int link, List<CsStatement> body)
    {
        if (shape.SkipsAWrapper && SkipTakeLoop.Left(shape, link) is { } left)
        {
            return Limited(shape, link, left, body);
        }

        var operand = Cs.Id(shape.Local(link));
        var walked = shape.Plan.Stages[link].OperandRoot == RootKind.List && !Passes(shape, segment)
            ? ToListNames.Marshal("AsSpan").Call(operand)
            : operand;
        return HeldWalk.Releases(shape) && shape.Plan.Stages[link].OperandRoot == RootKind.Collection
            ? Released(shape, link, walked, body)
            : TypeSpelling.ForEach(shape.Element(link), FusedLoop.Item, walked, Cs.Body([.. body]));
    }

    private static CsStatement Released(ChainShape shape, int link, CsExpression operand, List<CsStatement> body)
    {
        var enumerator = Cs.Id(FusedLoop.Enumerator);
        var read = Cs.Local(shape.Element(link), FusedLoop.Item, enumerator.Member("Current"));
        var loop = Cs.While(enumerator.Member("MoveNext").Call(), Cs.Body([read, .. body]));
        return Cs.Block(
        [
            Cs.Var(FusedLoop.Enumerator, operand.Member("GetEnumerator").Call()),
            .. HeldWalk.Walked(enumerator, [loop]),
        ]);
    }
}
