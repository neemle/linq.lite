using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The ways a part is asked: its own body from the table, its elements one by one, or one operand by its index.
internal static class PartWalk
{
    public static PartTry Asked(ChainShape source, Func<CsExpression, IEnumerable<CsStatement>> answer) => new(
    [
        Cs.Block(
        [
            DeadSkip.Items(source, Cs.Id(DeadSkip.Root)),
            .. TerminalBuilder.Answer(source, new TerminalExit(answer, [], [])),
        ]),
    ]);

    public static PartTry Enumerated(ChainShape shape, int end, Func<ChainShape, IEnumerable<CsStatement>> body) => new(
    [
        Cs.Block([Items(shape, end), .. body(shape.Before(end, TerminalKind.Sum))]),
    ]);

    public static PartTry FirstOf(ChainShape shape, int end, Func<CsExpression, IEnumerable<CsStatement>> answer)
    {
        var walked = shape.Before(end, TerminalKind.Sum);
        List<CsStatement> body = [Items(shape, end), .. SegmentWalk.Counted(walked)];
        foreach (var segment in Segment.Of(shape.Plan, end))
        {
            body.AddRange(segment.Link is null && walked.WalksWindow && !Filters(shape, 0, end)
                ? [WindowTerminal.Front(walked, answer)]
                : SegmentWalk.Of(walked, segment, end, false, current => answer(Cs.Id(current))));
            if (segment.Link is { } link && shape.IsItem(link) && !Filters(shape, link + 1, end))
            {
                return new PartTry([Cs.Block([.. body])], true);
            }
        }

        return new PartTry([Cs.Block([.. body])]);
    }

    public static bool Filters(ChainShape shape, int start, int end) => shape.Plan.Stages.Take(end).Skip(start)
        .Any(stage => OperatorTraits.Filters(stage.Operator));

    public static IEnumerable<CsStatement> Selected(
        ChainShape shape,
        WrapperPart run,
        CsExpression value,
        Func<CsExpression, IEnumerable<CsStatement>> answer)
    {
        var picked = "picked" + run.Start;
        var body = new List<CsStatement> { Cs.Local(shape.Element(run.Start), picked, value) };
        var current = FusedLoop.Between(shape, run.Start..run.End, picked, false, body);
        return [Cs.Block([.. body, .. answer(Cs.Id(current))])];
    }

    public static (CsExpression Held, CsExpression Length) Collection(ChainShape shape, int link) => link < 0
        ? (Cs.Id(DeadSkip.Root), DeadSkip.RootLength(shape))
        : (Cs.Id(shape.Local(link)), WrappedTerminal.OperandLength(shape, link));

    private static CsStatement Items(ChainShape shape, int end) => DeadSkip.Items(
        shape.Before(Math.Min(end, shape.FirstWrapper), TerminalKind.Sum),
        Cs.Id(DeadSkip.Root));
}
