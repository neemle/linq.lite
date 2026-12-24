using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// ToList of a source that runs lambdas, with parts around it: sized by the reference's cheap count, or buffered.
internal static class WrappedToList
{
    public static IEnumerable<CsStatement> Counted(ChainShape shape, TerminalExit exit)
    {
        var list = Cs.Id(shape.Accumulator);
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var (counting, whole) = WrappedTerminal.Cheap(shape);
        CsStatement[] sized = [.. counting, Cs.Local(type, shape.Accumulator, NodeFactory.New(type, whole))];
        return sized
            .Concat(Segment.Of(shape.Plan).SelectMany(segment => Added(shape, segment, list)))
            .Concat(exit.Answer(list));
    }

    public static IEnumerable<CsStatement> Buffered(ChainShape shape, TerminalExit exit)
    {
        var segments = Segment.Of(shape.Plan);
        var tail = Tail(shape);
        var walked = segments.Take(segments.Count - tail.Count);
        return BufferedCollection.Over(
            shape,
            builder => walked.SelectMany(segment => Walked(shape, segment, builder)),
            builder => tail.Count == 0
                ? exit.Answer(builder.Member("ToList").Call())
                : WrappedTerminal.Finished(shape, tail, builder, exit));
    }

    // The parts no lambda runs after, if an operand is among them: these are copied, not added one by one.
    public static IReadOnlyList<Segment> Tail(ChainShape shape)
    {
        var tail = Segment.Of(shape.Plan).Reverse()
            .TakeWhile(segment => segment.Link is not null && !SegmentWalk.Passes(shape, segment))
            .Reverse()
            .ToList();
        return tail.Any(segment => shape.IsSequence(segment.Link!.Value)) ? tail : [];
    }

    private static IEnumerable<CsStatement> Added(ChainShape shape, Segment segment, CsExpression list) =>
        segment.Link is { } link && shape.IsSequence(link) && !SegmentWalk.Passes(shape, segment)
            ? [Cs.Statement(list.Member("AddRange").Call(Cs.Id(shape.Local(link))))]
            : Walked(shape, segment, list);

    private static IEnumerable<CsStatement> Walked(ChainShape shape, Segment segment, CsExpression target) =>
        SegmentWalk.Of(
            shape,
            segment,
            false,
            current => [Cs.Statement(target.Member("Add").Call(Cs.Id(current)))]);
}
