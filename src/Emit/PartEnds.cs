using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// TryGetFirst and TryGetLast of the reference: AppendPrependN has no override and enumerates, the others ask on.
internal static class PartEnds
{
    private const string Size = "held";

    public static PartTry First(ChainShape shape, int end, Func<CsExpression, IEnumerable<CsStatement>> answer)
    {
        var part = WrapperPart.Of(shape.Plan, end);
        if (end == 0)
        {
            return FirstHeld(shape, -1, answer);
        }

        if (part.HoldsItems)
        {
            var before = Links(shape, part, OperatorKind.Prepend).LastOrDefault(-1);
            return before >= 0
                ? Item(shape, before, answer)
                : FirstOfItems(shape, part, answer)
                    .Else(() => Item(shape, Links(shape, part, OperatorKind.Append).First(), answer));
        }

        if (part.IsWrapper)
        {
            return Enumerable.Range(part.Start, end - part.Start).Aggregate(
                First(shape, part.Start, answer),
                (tried, link) => tried.Else(() => FirstHeld(shape, link, answer)));
        }

        return part.Start == 0 ? PartWalk.Asked(shape.Before(end, TerminalKind.First), answer)
            : PartWalk.Filters(shape, part.Start, end) ? PartWalk.FirstOf(shape, end, answer)
            : First(shape, part.Start, value => PartWalk.Selected(shape, part, value, answer));
    }

    public static PartTry Last(ChainShape shape, int end, Func<CsExpression, IEnumerable<CsStatement>> answer)
    {
        var part = WrapperPart.Of(shape.Plan, end);
        if (end == 0)
        {
            return LastHeld(shape, -1, answer);
        }

        if (part.HoldsItems)
        {
            var after = Links(shape, part, OperatorKind.Append).LastOrDefault(-1);
            var first = Links(shape, part, OperatorKind.Prepend).FirstOrDefault(-1);
            return after >= 0
                ? Passed(shape, part).Else(() => Item(shape, after, answer))
                : LastOfItems(shape, part, answer).Else(() => Item(shape, first, answer));
        }

        if (part.IsWrapper)
        {
            return Enumerable.Range(part.Start, end - part.Start).Reverse()
                .Aggregate(new PartTry([]), (tried, link) => tried.Else(() => LastHeld(shape, link, answer)))
                .Else(() => Last(shape, part.Start, answer));
        }

        return part.Start == 0 ? PartWalk.Asked(shape.Before(end, TerminalKind.Last), answer)
            : PartWalk.Filters(shape, part.Start, end)
                ? PartWalk.Enumerated(shape, end, walked => FullScanTerminal.Closed(walked, Found(answer)))
            : Last(shape, part.Start, value => PartWalk.Selected(shape, part, value, answer));
    }

    private static PartTry FirstOfItems(
        ChainShape shape,
        WrapperPart part,
        Func<CsExpression, IEnumerable<CsStatement>> answer) =>
        IsOne(part) || shape.StateAt(part.Start)!.HoldsOnlyCollections
            ? First(shape, part.Start, answer)
            : PartWalk.FirstOf(shape, part.Start, answer);

    private static PartTry LastOfItems(
        ChainShape shape,
        WrapperPart part,
        Func<CsExpression, IEnumerable<CsStatement>> answer) =>
        IsOne(part) || shape.StateAt(part.Start)!.HoldsOnlyCollections
            ? Last(shape, part.Start, answer)
            : PartWalk.Enumerated(shape, part.Start, walked => FullScanTerminal.Matching(walked, Found(answer)));

    private static PartTry Passed(ChainShape shape, WrapperPart part)
    {
        if (IsOne(part))
        {
            return new PartTry([]);
        }

        if (shape.Plan.Stages.Take(part.Start).Any(stage => stage.ArgumentKind == ArgumentKind.Delegate))
        {
            return PartWalk.Enumerated(shape, part.Start, walked => Segment.Of(walked.Plan)
                .Where(segment => SegmentWalk.Passes(walked, segment))
                .SelectMany(segment => SegmentWalk.Of(walked, segment, part.Start, true, _ => [])));
        }

        return shape.Plan.Root == RootKind.List && shape.StateAt(part.Start)!.Window is not null
            ? Read(shape, part)
            : new PartTry([]);
    }

    private static PartTry Read(ChainShape shape, WrapperPart part) =>
        PartWalk.Enumerated(shape, part.Start, walked =>
        [
            Cs.If(
                WindowCopy.Exact(walked, CsOperator.NotEqual),
                Cs.Body([.. Segment.Of(walked.Plan).Where(segment => segment.Link is null)
                    .SelectMany(segment => SegmentWalk.Of(walked, segment, part.Start, true, _ => []))])),
        ]);

    private static bool IsOne(WrapperPart part) => part.End - part.Start == 1;

    private static IEnumerable<int> Links(ChainShape shape, WrapperPart part, OperatorKind op) =>
        Enumerable.Range(part.Start, part.End - part.Start).Where(link => shape.Plan.Stages[link].Operator == op);

    private static TerminalExit Found(Func<CsExpression, IEnumerable<CsStatement>> answer) => new(answer, [], []);

    private static PartTry Item(ChainShape shape, int link, Func<CsExpression, IEnumerable<CsStatement>> answer) =>
        new([.. answer(Cs.Id(shape.Local(link)))], true);

    private static PartTry FirstHeld(ChainShape shape, int link, Func<CsExpression, IEnumerable<CsStatement>> answer)
    {
        var (held, length) = PartWalk.Collection(shape, link);
        var some = Cs.Binary(CsOperator.NotEqual, length, Cs.Literal(0));
        return new PartTry([Cs.If(some, Cs.Body([.. answer(NodeFactory.Index(held, Cs.Literal(0)))]))]);
    }

    private static PartTry LastHeld(ChainShape shape, int link, Func<CsExpression, IEnumerable<CsStatement>> answer)
    {
        var (held, length) = PartWalk.Collection(shape, link);
        var size = Cs.Id(Size);
        var last = NodeFactory.Index(held, Arithmetic.Difference(size, Cs.Literal(1)));
        return new PartTry(
        [
            Cs.Block(
            [
                NodeFactory.Int(Size, length),
                Cs.If(Cs.Binary(CsOperator.NotEqual, size, Cs.Literal(0)), Cs.Body([.. answer(last)])),
            ]),
        ]);
    }
}
