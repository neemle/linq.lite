using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The only enumeration of a wrapped source: segment by segment, each through the stages after the link it entered at.
internal static class SegmentWalk
{
    // An item is in no loop: where `use` continues one, `straight` is the same without it.
    public static IEnumerable<CsStatement> Over(
        ChainShape shape,
        int end,
        bool discardLast,
        Func<string, IEnumerable<CsStatement>> use,
        Func<string, IEnumerable<CsStatement>>? straight = null) =>
        Segment.Of(shape.Plan).SelectMany(segment => Of(
            shape,
            segment,
            end,
            discardLast,
            segment.Link is { } link && shape.IsItem(link) ? straight ?? use : use));

    public static IEnumerable<CsStatement> Of(
        ChainShape shape,
        Segment segment,
        int end,
        bool discardLast,
        Func<string, IEnumerable<CsStatement>> use)
    {
        if (segment.Link is { } item && shape.IsItem(item))
        {
            return Passes(shape, segment)
                ? [Cs.Block([.. Through(shape, item + 1, end, shape.Local(item), discardLast, use)])]
                : use(shape.Local(item));
        }

        var body = new List<CsStatement>();
        var first = segment.Link + 1 ?? 0;
        var current = FusedLoop.Between(shape, first..end, FusedLoop.Item, discardLast, body);
        body.AddRange(use(current));
        return segment.Link is { } link ? [Operand(shape, segment, link, body)] : FusedLoop.Over(shape, body);
    }

    public static bool Passes(ChainShape shape, Segment segment) =>
        TerminalForms.CallsLambda(shape.Plan.Terminal.Kind)
        || Enumerable.Range(0, shape.Stages).Skip(segment.Link + 1 ?? 0).Any(shape.IsDelegate);

    // An item is in no loop, so what follows a Where on it stands inside the test.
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

    // A list operand is walked as a span, taken where its part starts, unless a lambda follows that may change it.
    private static CsStatement Operand(ChainShape shape, Segment segment, int link, List<CsStatement> body)
    {
        var operand = Cs.Id(shape.Local(link));
        var walked = shape.Plan.Stages[link].OperandRoot == RootKind.List && !Passes(shape, segment)
            ? ToListNames.Marshal("AsSpan").Call(operand)
            : operand;
        return Cs.ForEach(shape.Element(link), FusedLoop.Item, walked, Cs.Body([.. body]));
    }
}
