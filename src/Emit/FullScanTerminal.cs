using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Every element is read; behind the cut the Selects run for the kept element alone.
internal static class FullScanTerminal
{
    public const string Found = "found";
    public const string Kept = "kept";
    private const string Mapped = "mapped";
    private const string Value = "value";
    private const string Place = "place";
    private const string Repeated = "repeated";

    public static IEnumerable<CsStatement> Closed(ChainShape shape, TerminalExit exit) => OpenCut.Applies(shape)
        ? OpenCut.Tests(shape).Concat(OpenCut.Declared(shape)).Concat(Statements(shape, shape.Cut, exit, false))
        : Statements(shape, shape.Cut, exit, MapsBeforeTheDispose(shape));

    private static bool MapsBeforeTheDispose(ChainShape shape) => shape.WalksCollection
        && !shape.MapsAfterTheDispose
        && shape.Cut < shape.Stages
        && shape.Plan.Stages.Take(shape.Cut).All(stage => stage.Operator == OperatorKind.Where);

    public static IEnumerable<CsStatement> Matching(ChainShape shape, TerminalExit exit) =>
        Statements(shape, shape.Stages, exit, false);

    public static IEnumerable<CsStatement> Trailing(ChainShape shape, TerminalExit exit) =>
        shape.MovesTheCut ? Moving(shape, shape.TrailingCuts, exit)
            : Statements(shape, shape.TrailingCut, exit, false);

    // System.Linq's Single() disposes before it refuses a second element: the walk is jumped out of, and every
    // using and finally around it has run at the label. Single(predicate) throws where it stands, as this does.
    private static IEnumerable<CsStatement> Statements(
        ChainShape shape,
        int cut,
        TerminalExit exit,
        bool mapsBeforeTheDispose)
    {
        if (exit.Second.Count == 0 || TerminalForms.TakesPredicate(shape.Plan.Terminal.Kind))
        {
            return Scanned(shape, cut, exit, mapsBeforeTheDispose);
        }

        var jumping = exit with { Second = [new CsStatement(StatementKind.Goto, null!, Repeated)] };
        var scan = Scanned(shape, cut, jumping, mapsBeforeTheDispose);
        var target = new CsStatement(StatementKind.Label, null!, Repeated) { Body = Cs.Body(exit.Second[0]) };
        return [Cs.Block([.. scan, target])];
    }

    private static IEnumerable<CsStatement> Scanned(
        ChainShape shape,
        int cut,
        TerminalExit exit,
        bool mapsBeforeTheDispose)
    {
        yield return Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false));
        yield return Declared(shape, Kept, cut);
        var open = OpenCut.Applies(shape) && cut == shape.Cut;
        var after = new List<CsStatement>();
        var last = open
            ? OpenCut.OnTheAnswer(shape, Kept, after)
            : Selected(shape, cut..shape.Stages, Kept, Value, after);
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

    private static IEnumerable<CsStatement> Moving(ChainShape shape, IReadOnlyList<int> cuts, TerminalExit exit)
    {
        yield return Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false));
        foreach (var cut in cuts)
        {
            yield return Declared(shape, Kept + cut, cut);
        }

        var body = new List<CsStatement>();
        var current = FusedLoop.Item;
        var from = 0;
        foreach (var cut in cuts)
        {
            current = FusedLoop.Between(shape, from..cut, current, false, body);
            from = cut;
            CsStatement[] kept =
            [
                Cs.Statement(Cs.Assign(Cs.Id(Kept + cut), Cs.Id(current))),
                Cs.Statement(Cs.Assign(Cs.Id(Found), Cs.Literal(true))),
            ];
            if (cut == cuts[^1])
            {
                body.AddRange(kept);
            }
            else
            {
                body.Add(Cs.If(Placed(cut), Cs.Body([.. kept, Cs.Continue()])));
            }
        }

        foreach (var statement in FusedLoop.Over(shape, body))
        {
            yield return statement;
        }

        yield return Cs.If(Cs.Id(Found), Cs.Body([.. Carried(shape, cuts, exit)]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    public static List<CsStatement> Carried(ChainShape shape, IReadOnlyList<int> cuts, TerminalExit exit)
    {
        var after = new List<CsStatement>();
        var value = Kept + cuts[0];
        for (var next = 1; next < cuts.Count; next++)
        {
            var (from, cut) = (cuts[next - 1], cuts[next]);
            var moved = Mapped + cut;
            var steps = new List<CsStatement>();
            var last = Selected(shape, from..cut, value, Value, steps);
            steps.Add(Cs.Statement(Cs.Assign(Cs.Id(moved), Cs.Id(last))));
            after.Add(Cs.Local(shape.Element(cut), moved, Cs.Id(Kept + cut)));
            after.Add(Cs.If(Placed(from), Cs.Body([.. steps])));
            value = moved;
        }

        var final = Selected(shape, cuts[^1]..shape.Stages, value, Value, after);
        after.AddRange(exit.Answer(Cs.Id(final)));
        return after;
    }

    public static string Selected(
        ChainShape shape,
        System.Range stages,
        string start,
        string stem,
        List<CsStatement> body)
    {
        var current = start;
        foreach (var stage in Enumerable.Range(0, shape.Stages).Take(stages).Where(shape.IsDelegate))
        {
            var call = Cs.Id(shape.Local(stage)).Call(Cs.Id(current));
            current = stem + stage;
            body.Add(Cs.Local(shape.Element(stage + 1), current, call));
        }

        return current;
    }

    private static CsStatement Declared(ChainShape shape, string name, int cut) =>
        Cs.Local(shape.Element(cut), name, NodeFactory.NullForgiving(NodeFactory.Default()));

    private static CsExpression Placed(int cut) =>
        Cs.Binary(CsOperator.LessThanOrEqual, Cs.Id(Place), Cs.Literal(cut));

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
        return FusedLoop.Over(shape, body, ending: answer);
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
