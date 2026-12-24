using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The ways a part is asked: its own body from the table, its elements one by one, or one operand by its index.
internal static class PartWalk
{
    // The source below the first wrapper answers with the body the table gives its state, in a block of its own.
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

    // The first element that arrives; behind an item that no Where can refuse there is nothing to write.
    public static PartTry FirstOf(ChainShape shape, int end, Func<CsExpression, IEnumerable<CsStatement>> answer)
    {
        var walked = shape.Before(end, TerminalKind.Sum);
        var body = new List<CsStatement> { Items(shape, end) };
        foreach (var segment in Segment.Of(shape.Plan, end))
        {
            body.AddRange(SegmentWalk.Of(walked, segment, end, false, current => answer(Cs.Id(current))));
            if (segment.Link is { } link && shape.IsItem(link) && !Filters(shape, link + 1, end))
            {
                return new PartTry([Cs.Block([.. body])], true);
            }
        }

        return new PartTry([Cs.Block([.. body])]);
    }

    public static bool Filters(ChainShape shape, int start, int end) => shape.Plan.Stages.Take(end).Skip(start)
        .Any(stage => OperatorTraits.Filters(stage.Operator));

    // The selectors of a run over a wrapper, on the one element its source answers with.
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

    // A bare array or list, the root at link -1 or an operand.
    public static (CsExpression Held, CsExpression Length) Collection(ChainShape shape, int link) => link < 0
        ? (Cs.Id(DeadSkip.Root), DeadSkip.RootLength(shape))
        : (Cs.Id(shape.Local(link)), WrappedTerminal.OperandLength(shape, link));

    private static CsStatement Items(ChainShape shape, int end) => DeadSkip.Items(
        shape.Before(Math.Min(end, shape.FirstWrapper), TerminalKind.Sum),
        Cs.Id(DeadSkip.Root));
}
