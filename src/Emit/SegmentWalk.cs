using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The only enumeration of a wrapped source: segment by segment, each through the stages after the link it entered at.
internal static class SegmentWalk
{
    public static IEnumerable<CsStatement> Over(
        ChainShape shape,
        bool discardLast,
        Func<string, IEnumerable<CsStatement>> use) =>
        Segment.Of(shape.Plan).SelectMany(segment => Of(shape, segment, discardLast, use));

    public static IEnumerable<CsStatement> Of(
        ChainShape shape,
        Segment segment,
        bool discardLast,
        Func<string, IEnumerable<CsStatement>> use)
    {
        if (segment.Link is { } item && shape.IsItem(item))
        {
            return use(shape.Local(item));
        }

        var body = new List<CsStatement>();
        var first = segment.Link + 1 ?? 0;
        var current = FusedLoop.Between(shape, first..shape.Stages, FusedLoop.Item, discardLast, body);
        body.AddRange(use(current));
        return segment.Link is { } link ? [Operand(shape, link, body)] : FusedLoop.Over(shape, body);
    }

    public static bool Passes(ChainShape shape, Segment segment) =>
        Enumerable.Range(0, shape.Stages).Skip(segment.Link + 1 ?? 0).Any(shape.IsDelegate);

    // A list operand is walked as a span, taken where its part starts.
    private static CsStatement Operand(ChainShape shape, int link, List<CsStatement> body)
    {
        var operand = Cs.Id(shape.Local(link));
        var walked = shape.Plan.Stages[link].OperandRoot == RootKind.List
            ? ToListNames.Marshal("AsSpan").Call(operand)
            : operand;
        return Cs.ForEach(shape.Element(link), FusedLoop.Item, walked, Cs.Body([.. body]));
    }
}
