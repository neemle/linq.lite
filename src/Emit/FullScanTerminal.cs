using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class FullScanTerminal
{
    private const string Found = "found";
    private const string Kept = "kept";

    public static IEnumerable<CsStatement> Closed(ChainShape shape, TerminalExit exit) => OpenCut.Applies(shape)
        ? OpenCut.Tests(shape).Concat(OpenCut.Declared(shape)).Concat(Statements(shape, shape.Cut, exit, false))
        : Statements(shape, shape.Cut, exit, MapsBeforeTheDispose(shape));

    // Any iterator but a Where, which folds into the mapping one, disposes the source before the last item is mapped.
    private static bool MapsBeforeTheDispose(ChainShape shape) => shape.WalksCollection
        && shape.Cut < shape.Stages
        && shape.Plan.Stages.Take(shape.Cut).All(stage => stage.Operator == OperatorKind.Where);

    public static IEnumerable<CsStatement> Matching(ChainShape shape, TerminalExit exit) =>
        Statements(shape, shape.Stages, exit, false);

    public static IEnumerable<CsStatement> Trailing(ChainShape shape, TerminalExit exit) =>
        Statements(shape, shape.TrailingCut, exit, false);

    private static IEnumerable<CsStatement> Statements(
        ChainShape shape,
        int cut,
        TerminalExit exit,
        bool mapsBeforeTheDispose)
    {
        yield return Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false));
        yield return Cs.Local(shape.Element(cut), Kept, NodeFactory.NullForgiving(NodeFactory.Default()));
        var open = OpenCut.Applies(shape) && cut == shape.Cut;
        var after = new List<CsStatement>();
        var last = open
            ? OpenCut.OnTheAnswer(shape, Kept, after)
            : FusedLoop.Between(shape, cut..shape.Stages, Kept, false, after);
        after.AddRange(exit.Answer(Cs.Id(last)));
        var answer = Cs.If(Cs.Id(Found), Cs.Body([.. after]));
        var taken = Taken(shape, exit, open || mapsBeforeTheDispose);
        var scan = mapsBeforeTheDispose
            ? Answering(shape, cut, answer, exit)
            : SegmentWalk.Over(
                shape,
                cut,
                false,
                current => [.. TerminalTest.Refused(shape, current), .. Keeping(shape, current, open, exit, taken)],
                current => TerminalTest.Guarded(shape, current, Keeping(shape, current, open, exit, taken)));
        foreach (var statement in scan)
        {
            yield return statement;
        }

        if (taken is not null)
        {
            yield return Cs.Statement(Cs.Assign(Cs.Id(Found), SkipTakeLoop.Any(taken)));
        }

        yield return answer;
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Answering(
        ChainShape shape,
        int cut,
        CsStatement answer,
        TerminalExit exit)
    {
        var body = new List<CsStatement>();
        var current = FusedLoop.Between(shape, 0..cut, FusedLoop.Item, false, body);
        body.AddRange(TerminalTest.Refused(shape, current));
        body.AddRange(Keeping(shape, current, false, exit, null));
        return FusedLoop.Over(shape, body, answer);
    }

    private static PartitionGroup? Taken(ChainShape shape, TerminalExit exit, bool mapped) =>
        !mapped && exit.Second.Count == 0 && shape.Plan.Terminal.Arguments.Length == 0
            ? SkipTakeLoop.Delivering(shape)
            : null;

    private static CsStatement[] Keeping(
        ChainShape shape,
        string current,
        bool open,
        TerminalExit exit,
        PartitionGroup? taken) =>
    [
        .. exit.Second.Count > 0 ? new[] { Cs.If(Cs.Id(Found), Cs.Body([.. exit.Second])) } : [],
        Cs.Statement(Cs.Assign(Cs.Id(Kept), Cs.Id(current))),
        .. open ? OpenCut.InTheScan(shape, Kept) : [],
        .. taken is null ? new[] { Cs.Statement(Cs.Assign(Cs.Id(Found), Cs.Literal(true))) } : [],
    ];
}
