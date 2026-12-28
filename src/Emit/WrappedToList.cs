using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// ToList of a source that runs lambdas, with parts around it: sized by the reference's cheap count, or buffered.
internal static class WrappedToList
{
    private const string Whole = "whole";
    public const string Span = "span";
    public const string At = "at";

    public static IEnumerable<CsStatement> Counted(ChainShape shape, TerminalExit exit) =>
        EmptyOperand.Beside(shape, exit, Sized(shape, exit));

    private static IEnumerable<CsStatement> Sized(ChainShape shape, TerminalExit exit)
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
        if (GrownList.Applies(shape))
        {
            return GrownList.Statements(shape, exit);
        }

        var segments = Segment.Of(shape.Plan);
        var tail = Tail(shape);
        var walked = segments.Take(segments.Count - tail.Count);
        return BufferedCollection.Over(
            shape,
            builder => SegmentWalk.Counted(shape)
                .Concat(walked.SelectMany(segment => Buffered(shape, segment, builder))),
            builder => tail.Count == 0
                ? exit.Answer(builder.Member(TerminalForms.Method(shape.Plan.Terminal.Kind)).Call())
                : WrappedTerminal.Finished(shape, tail, builder, exit));
    }

    public static IEnumerable<CsStatement> Filled(ChainShape shape, TerminalExit exit)
    {
        var list = Cs.Id(shape.Accumulator);
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var run = WrapperPart.Of(shape.Plan, shape.TerminalIndex).Start;
        var (counting, whole) = WrappedTerminal.Cheap(shape);
        var held = Cs.Id(Whole);
        CsStatement[] sized =
        [
            .. counting,
            NodeFactory.Int(Whole, whole),
            Cs.If(
                Cs.Binary(CsOperator.Equal, held, Cs.Literal(0)),
                Cs.Body([.. exit.Answer(NodeFactory.New(type))])),
            Cs.Local(type, shape.Accumulator, NodeFactory.New(type, held)),
            Cs.Statement(ToListNames.Marshal("SetCount").Call(list, held)),
            Cs.Local(ToListNames.SpanOver(type), Span, ToListNames.Marshal("AsSpan").Call(list)),
            NodeFactory.Int(At, Cs.Literal(0)),
        ];
        return sized
            .Concat(Segment.Of(shape.Plan).SelectMany(segment => SegmentWalk.Of(
                shape, segment, run, false, current => Placed(shape, run, current))))
            .Concat(exit.Answer(list));
    }

    public static List<CsStatement> Placed(ChainShape shape, int run, string current) =>
        [.. Stored(shape, run, current), Cs.Statement(Arithmetic.Next(Cs.Id(At)))];

    private static List<CsStatement> Stored(ChainShape shape, int run, string current)
    {
        var place = NodeFactory.Index(Cs.Id(Span), Cs.Id(At));
        if (shape.Stages == run + 1 && shape.IsDelegate(run)
            && !OperatorTraits.Indexed(shape.Plan.Stages[run].Operator))
        {
            return [Cs.Statement(Cs.Assign(place, Cs.Id(shape.Local(run)).Call(Cs.Id(current))))];
        }

        var body = new List<CsStatement> { Cs.Statement(Cs.Assign(Cs.Id("_"), place)) };
        var value = FusedLoop.Between(shape, run..shape.Stages, current, false, body);
        body.Add(Cs.Statement(Cs.Assign(place, Cs.Id(value))));
        return body;
    }

    public static IReadOnlyList<Segment> Tail(ChainShape shape)
    {
        var tail = Segment.Of(shape.Plan).Reverse()
            .TakeWhile(segment => segment.Link is not null && !SegmentWalk.Passes(shape, segment))
            .Reverse()
            .ToList();
        return tail.Any(segment => shape.IsSequence(segment.Link!.Value)) || FillsBehind(shape) ? tail : [];
    }

    private static bool FillsBehind(ChainShape shape) => shape.Plan.Terminal.Kind == TerminalKind.ToArray
        && shape.State?.Kind == UnitKind.AppendPrependN;

    private static IEnumerable<CsStatement> Added(ChainShape shape, Segment segment, CsExpression list)
    {
        if (WindowCopy.Wrapped(shape, segment))
        {
            var before = Segment.Of(shape.Plan).TakeWhile(one => one.Link is not null).Count();
            return [WindowCopy.IntoList(shape, list, before)];
        }

        return segment.Link is { } link && shape.IsSequence(link) && !shape.IsGeneratedOperand(link)
            && !SegmentWalk.Passes(shape, segment)
            ? [Cs.Statement(list.Member("AddRange").Call(Cs.Id(shape.Local(link))))]
            : Walked(shape, segment, list);
    }

    public static IEnumerable<CsStatement> Walked(ChainShape shape, Segment segment, CsExpression target) =>
        SegmentWalk.Of(
            shape,
            segment,
            shape.Stages,
            false,
            current => [Cs.Statement(target.Member("Add").Call(Cs.Id(current)))]);

    public static IEnumerable<CsStatement> Buffered(ChainShape shape, Segment segment, CsExpression builder) =>
        SegmentWalk.Of(
            shape,
            segment,
            shape.Stages,
            false,
            current => BufferedCollection.Stored(shape, builder, current));
}
