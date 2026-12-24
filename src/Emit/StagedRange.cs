using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Past the bound on bodies, one body answers every mix that has a range from the end: each range is a stage.
internal static class StagedRange
{
    public const string Place = "place";

    private const string Final = "finalAt";
    private const string Target = "target";
    private const string Span = "span";
    private const string Barred = "barred";
    private const string Open = "open";
    private const string Direct = "direct";
    private const string Ahead = "ahead";
    private const string Width = "width";
    private const string Phase = "phase";
    private const string Pulled = "pulled";
    private const string Room = "room";
    private const string Position = "position";
    private const string Enumerator = "enumerator";
    private const string Entry = "entry";
    private const string Tail = "tail";
    private const string Keeps = "keeps";
    private const string Holds = "holds";
    private const string Anchor = "anchorAt";
    private const string Pending = "pendingAt";
    private const string Left = "leftAt";
    private const string Ring = "ring";
    private const string Limit = "limit";
    private const string Before = "before";
    private const string Feed = "feed";
    private const string At = "at";

    public static IEnumerable<CsStatement> Choosing(
        ChainShape shape,
        IEnumerable<CsStatement> started,
        Func<ChainShape, IEnumerable<CsStatement>> answered)
    {
        var fromEnd = shape.RangeLinks
            .Select(link => RangeBounds.FromEnd(Cs.Id(shape.Local(link))))
            .Aggregate((all, one) => Cs.Binary(CsOperator.OrElse, all, one));
        return [Cs.If(fromEnd, Cs.Body([.. Chosen(shape, answered)]), Cs.Block([.. started]))];
    }

    // A compiler iterator grows a list one Add at a time: the chain ends with an index form or a range from the end.
    private static IEnumerable<CsStatement> Chosen(
        ChainShape shape,
        Func<ChainShape, IEnumerable<CsStatement>> answered)
    {
        var root = UnitTable.Start(shape.Plan.Root);
        var whereState = UnitTable.WhereOver(root);
        var last = shape.Plan.Stages.Length - 1;
        var lists = shape.Plan.Terminal.Kind == TerminalKind.ToList;
        if (lists && OperatorTraits.Indexed(shape.Plan.Stages[last].Operator))
        {
            return Folded(shape, UnitTable.OpaqueOver(root), answered);
        }

        if (!lists || !shape.IsRange(last))
        {
            return Folded(shape, whereState, answered);
        }

        var grown = Folded(shape, UnitTable.OpaqueOver(root), answered);
        return
        [
            Cs.If(
                RangeBounds.FromEnd(Cs.Id(shape.Local(last))),
                Cs.Body([.. grown]),
                Cs.Block([.. Folded(shape, whereState, answered)])),
        ];
    }

    private static IEnumerable<CsStatement> Folded(
        ChainShape shape,
        UnitState state,
        Func<ChainShape, IEnumerable<CsStatement>> answered) => DeadSkip.Choosing(
        shape.StagedAs(state),
        staged => Bounds(shape, staged).Concat(Answered(staged, answered)));

    private static IEnumerable<CsStatement> Answered(
        ChainShape shape,
        Func<ChainShape, IEnumerable<CsStatement>> answered) => shape.Plan.Terminal.Kind switch
        {
            TerminalKind.Last or TerminalKind.LastOrDefault => Last(shape),
            _ => Numbered(shape) ? Counted(shape) : answered(shape),
        };

    // The terminals that ask for an element by its number: System.Linq runs the maps behind a count for that one alone.
    private static bool Numbered(ChainShape shape) => shape.Plan.Terminal.Kind
        is TerminalKind.Any or TerminalKind.First or TerminalKind.FirstOrDefault
        or TerminalKind.ElementAt or TerminalKind.ElementAtOrDefault;

    private static bool Lasting(ChainShape shape) =>
        shape.Plan.Terminal.Kind is TerminalKind.Last or TerminalKind.LastOrDefault;

    private static IEnumerable<int> Partitions(ChainShape shape) =>
        Enumerable.Range(0, shape.Stages).Where(shape.Counted);

    // Where the root's window ends at the latest: the first link that takes elements out or numbers them.
    private static int FirstBarrier(ChainShape shape) => Enumerable.Range(0, shape.Stages)
        .Where(stage => Bars(shape, stage))
        .DefaultIfEmpty(shape.Stages)
        .First();

    private static bool Bars(ChainShape shape, int stage) => OperatorTraits.Bars(shape.Plan.Stages[stage].Operator);

    private static bool Windowed(ChainShape shape) => Partitions(shape).Any(link => link < FirstBarrier(shape));

    private static IEnumerable<CsStatement> Bounds(ChainShape start, ChainShape shape)
    {
        foreach (var range in shape.RangeLinks)
        {
            yield return Cs.Var(Tail + range, RangeBounds.FromEnd(Cs.Id(shape.Local(range))));
            yield return Flag(Keeps + range);
            yield return Flag(Holds + range);
        }

        foreach (var link in Partitions(shape))
        {
            yield return Flag(Anchor + link);
            yield return Cs.Var(Pending + link, Cs.Literal(0));
            yield return Cs.Var(Left + link, Cs.Literal(int.MaxValue));
        }

        foreach (var flag in new[] { Barred, Open, Direct }.Where(flag => Read(shape, flag)))
        {
            yield return Flag(flag);
        }

        if (Read(shape, Place))
        {
            yield return Cs.Var(Place, Cs.Literal(0));
        }

        if (Numbered(shape))
        {
            yield return Cs.Var(Final, Cs.Literal(-1));
        }

        if (Windowed(shape))
        {
            yield return Cs.Var(WindowBounds.Min, Cs.Literal(0));
            yield return Cs.Var(WindowBounds.Max, Cs.Literal(int.MaxValue));
        }

        foreach (var statement in Enumerable.Range(0, shape.Stages).SelectMany(stage => Walked(start, shape, stage)))
        {
            yield return statement;
        }

        foreach (var statement in Composed(shape))
        {
            yield return statement;
        }
    }

    // A flag no statement reads is neither declared nor set: the generated code raises no compiler warning.
    private static bool Read(ChainShape shape, string name) => name switch
    {
        Barred => Windowed(shape),
        Direct => Partitions(shape).Any(link => !shape.IsRange(link)
            && shape.Plan.Stages[link].Operator == OperatorKind.Skip),
        Place => (Numbered(shape) || Lasting(shape)) && Cuts(shape).Count > 1,
        _ => true,
    };

    private static IEnumerable<CsStatement> Marked(ChainShape shape, params (string Flag, bool Value)[] marks) =>
        marks.Where(mark => Read(shape, mark.Flag)).Select(mark => Set(mark.Flag, mark.Value));

    // A link that takes elements out or numbers them: the maps in front of it run for every element it is given.
    private static IEnumerable<CsStatement> Placed(ChainShape shape, int link) =>
        [
            .. Read(shape, Place) ? [Set(Place, link)] : Array.Empty<CsStatement>(),
            .. Numbered(shape) ? [Set(Final, -1)] : Array.Empty<CsStatement>(),
        ];

    // A count that stands behind it: an element asked by number passes it in one step, the last one by the walk.
    private static IEnumerable<CsStatement> Stood(ChainShape shape, int link) =>
        Numbered(shape) ? [Set(Final, link)]
        : Read(shape, Place) ? [Set(Place, link)]
        : [];

    // Forwards: the window of the root, the kind of each range and the link at which each later window stands.
    private static IEnumerable<CsStatement> Walked(ChainShape start, ChainShape shape, int stage)
    {
        if (Bars(shape, stage))
        {
            var index = OperatorTraits.Indexed(shape.Plan.Stages[stage].Operator);
            return
            [
                .. Marked(shape, (Barred, true), (Open, true), (Direct, false)),
                .. Placed(shape, index ? stage + 1 : stage),
            ];
        }

        if (!shape.Counted(stage))
        {
            return Marked(shape, (Direct, false));
        }

        var held = Cs.Id(shape.Local(stage));
        var inside = stage < FirstBarrier(shape);
        CsStatement[] later = shape.IsRange(stage) ? [Ranged(shape, stage)] : Anchored(shape, stage);
        if (!inside)
        {
            return later;
        }

        CsStatement[] window = shape.IsRange(stage)
            ? [Resolved(start, shape, stage)]
            :
            [
                Cs.Statement(WindowBounds.Narrow(
                    start, shape.Plan.Stages[stage].Operator, Window(held), DeadSkip.Length(shape))),
            ];
        return [Cs.If(Cs.Unary(CsOperator.Not, Cs.Id(Barred)), Cs.Body(window), Cs.Block(later))];
    }

    private static (CsExpression Lower, CsExpression Upper, CsExpression Count) Window(CsExpression count) =>
        (Cs.Id(WindowBounds.Min), Cs.Id(WindowBounds.Max), count);

    private static CsStatement Resolved(ChainShape start, ChainShape shape, int range)
    {
        var held = Cs.Id(shape.Local(range));
        var length = DeadSkip.Length(shape);
        var earlier = Partitions(shape).Where(link => link < range).ToList();
        CsStatement Narrowed(OperatorKind op, string end) => Cs.Statement(WindowBounds.Narrow(
            start, op, Window(held.Member(end).Member("Value")), length));
        return Cs.If(
            Cs.Id(Tail + range),
            Cs.Body(
            [
                RangeBounds.Resolved(shape, range, earlier),
                .. Marked(shape, (Barred, true), (Open, true), (Direct, true)),
                .. Placed(shape, range),
            ]),
            Cs.Block(Narrowed(OperatorKind.Take, "End"), Narrowed(OperatorKind.Skip, "Start")));
    }

    // Behind a barrier a range from the end is a ring of its own; from the start it is a Take, so it is always live.
    private static CsStatement Ranged(ChainShape shape, int range)
    {
        var fromStart = Cs.Id(shape.Local(range)).Member("Start").Member("IsFromEnd");
        CsStatement[] ended =
        [
            Cs.If(fromStart, Cs.Body(Set(Keeps + range, true)), Cs.Block(Set(Holds + range, true))),
            .. Marked(shape, (Barred, true), (Open, true), (Direct, true)),
            .. Placed(shape, range),
        ];
        CsStatement[] started =
        [
            Cs.If(Cs.Id(Open), Cs.Body(
            [
                Set(Anchor + range, true),
                .. Marked(shape, (Open, false)),
                .. Stood(shape, range),
            ])),
        ];
        return Cs.If(Cs.Id(Tail + range), Cs.Body(ended), Cs.Block(started));
    }

    private static CsStatement[] Anchored(ChainShape shape, int link)
    {
        var positive = Cs.Binary(CsOperator.GreaterThan, Cs.Id(shape.Local(link)), Cs.Literal(0));
        var live = shape.Plan.Stages[link].Operator == OperatorKind.Take
            ? (CsExpression)Cs.Id(Open)
            : Cs.Binary(CsOperator.AndAlso, Cs.Id(Open), Cs.Binary(CsOperator.OrElse, positive, Cs.Id(Direct)));
        return
        [
            Cs.If(live, Cs.Body(
            [
                Set(Anchor + link, true),
                .. Marked(shape, (Open, false)),
                .. Stood(shape, link),
            ])),
        ];
    }

    // Backwards: the counts behind an anchor compose into one skip and one take that stand at it.
    private static IEnumerable<CsStatement> Composed(ChainShape shape)
    {
        yield return Cs.Var(Ahead, Cs.Literal(0L));
        yield return Cs.Var(Width, Cs.Literal(long.MaxValue));
        foreach (var link in Partitions(shape).Reverse())
        {
            var held = Cs.Id(shape.Local(link));
            if (shape.IsRange(link))
            {
                var start = held.Member("Start").Member("Value");
                yield return Cs.If(
                    Cs.Unary(CsOperator.Not, Cs.Id(Tail + link)),
                    Cs.Body(Skipped(start), Taken(held.Member("End").Member("Value"))));
            }
            else
            {
                yield return shape.Plan.Stages[link].Operator == OperatorKind.Skip
                    ? Skipped(Math("Max", held, Cs.Literal(0)))
                    : Taken(held);
            }

            yield return Cs.If(Cs.Id(Anchor + link), Cs.Body(
                Cs.Statement(Cs.Assign(Cs.Id(Pending + link), Clamped(Cs.Id(Ahead)))),
                Cs.Statement(Cs.Assign(Cs.Id(Left + link), Clamped(Cs.Id(Width)))),
                Cs.Statement(Cs.Assign(Cs.Id(Ahead), Cs.Literal(0L))),
                Cs.Statement(Cs.Assign(Cs.Id(Width), Cs.Literal(long.MaxValue)))));
        }
    }

    private static CsStatement Skipped(CsExpression count) =>
        Cs.Statement(Cs.Assign(Cs.Id(Ahead), Cs.Binary(CsOperator.Add, Cs.Id(Ahead), count)));

    private static CsStatement Taken(CsExpression count)
    {
        var rest = Cs.Binary(CsOperator.Subtract, count, Cs.Id(Ahead));
        var smaller = Math("Min", Cs.Id(Width), rest);
        return Cs.Statement(Cs.Assign(Cs.Id(Width), Math("Max", Cs.Literal(0L), smaller)));
    }

    public static string Between(
        ChainShape shape,
        string start,
        bool discardLast,
        List<CsStatement> body,
        Func<int, string, CsStatement?>? hook = null)
    {
        var from = 0;
        var current = start;
        foreach (var range in shape.RangeLinks)
        {
            var segment = new List<CsStatement>();
            var value = Segment(shape, from..range, current, discardLast, segment, hook);
            var passed = Passed(shape, range, value, segment);
            segment.AddRange(Counter(shape, range));
            var entry = Entry + range;
            segment.Add(Cs.Statement(Cs.Assign(Cs.Id(entry), Cs.Id(passed))));
            var runs = Cs.Binary(CsOperator.LessThanOrEqual, Cs.Id(Phase), Cs.Literal(from));
            body.Add(Cs.If(runs, Cs.Body([.. segment])));
            (from, current) = (range + 1, entry);
        }

        return Segment(shape, from..shape.Stages, current, discardLast, body, hook);
    }

    private static string Segment(
        ChainShape shape,
        Range stages,
        string current,
        bool discardLast,
        List<CsStatement> body,
        Func<int, string, CsStatement?>? hook)
    {
        for (var stage = stages.Start.Value; stage < stages.End.Value; stage++)
        {
            if (shape.Counted(stage))
            {
                body.AddRange(Counter(shape, stage));
                continue;
            }

            if (hook?.Invoke(stage, current) is { } taken)
            {
                body.Add(taken);
            }

            current = FusedLoop.Linked(shape, stage, current, discardLast && stage == shape.Stages - 1, body);
        }

        return current;
    }

    private static IEnumerable<CsStatement> Counter(ChainShape shape, int link)
    {
        var pending = Cs.Id(Pending + link);
        return
        [
            Cs.If(
                Cs.Binary(CsOperator.NotEqual, pending, Cs.Literal(0)),
                Cs.Body(Cs.Statement(Cs.PostDecrement(pending)), Cs.Continue())),
            Cs.Statement(Cs.PostDecrement(Cs.Id(Left + link))),
        ];
    }

    private static string Passed(ChainShape shape, int range, string current, List<CsStatement> body)
    {
        var passed = "passed" + range;
        var held = "shifted" + range;
        var ring = Cs.Id(Ring + range);
        var limit = Cs.Id(Limit + range);
        var before = Cs.Id(Before + range);
        body.Add(Cs.If(Cs.Id(Keeps + range), Cs.Body(
            Cs.Statement(ring.Member(RangeRingType.Keep).Call(Cs.Id(current), limit)),
            Cs.Continue())));
        body.Add(Cs.Local(shape.Element(range), passed, Cs.Id(current)));
        var out_ = NodeFactory.Out(NodeFactory.Declaration(shape.Element(range), held));
        var none = Cs.Unary(CsOperator.Not, ring.Member(RangeRingType.Pass).Call(Cs.Id(current), limit, out_));
        body.Add(Cs.If(Cs.Id(Holds + range), Cs.Body(
            Cs.If(
                Cs.Binary(CsOperator.NotEqual, before, Cs.Literal(0)),
                Cs.Body(Cs.Statement(Cs.PostDecrement(before)), Cs.Continue())),
            Cs.If(none, Cs.Body(Cs.Continue())),
            Cs.Statement(Cs.Assign(Cs.Id(passed), Cs.Id(held))))));
        return passed;
    }

    public static IEnumerable<CsStatement> Over(ChainShape shape, List<CsStatement> body)
    {
        var ranges = shape.RangeLinks;
        foreach (var statement in FusedLoop.Indexes(shape).Concat(ranges.SelectMany(range => Opened(shape, range))))
        {
            yield return statement;
        }

        var items = Cs.Id(ChainShape.ItemsName);
        var windowed = Windowed(shape);
        if (windowed)
        {
            yield return Cs.Var(Position, Cs.Id(WindowBounds.Min));
        }
        else if (shape.Plan.Root == RootKind.Array)
        {
            yield return Cs.Var(Position, Cs.Literal(0));
        }
        else
        {
            yield return Cs.Var(Enumerator, items.Member("GetEnumerator").Call());
        }

        yield return Cs.Var(Phase, Cs.Literal(0));
        CsStatement[] loop = [.. Pulling(shape, windowed), .. body];
        var released = ranges.Select(range => Cs.Statement(
            Cs.Id(Ring + range).Member(RangeRingType.Release).Call(NodeFactory.Ref(Slot(shape, range)))));
        yield return Cs.Try(Cs.Body(Cs.While(Cs.Literal(true), Cs.Body(loop))), null, Cs.Body([.. released]));
    }

    private static IEnumerable<CsStatement> Opened(ChainShape shape, int range)
    {
        var held = Cs.Id(shape.Local(range));
        var start = held.Member("Start").Member("Value");
        var keeps = Cs.Id(Keeps + range);
        var limit = Cs.Id(Limit + range);
        yield return Cs.Local(RangeRingType.Of(shape.Element(range)), Ring + range, NodeFactory.Default());
        yield return Cs.Var(
            Limit + range, NodeFactory.Conditional(keeps, start, held.Member("End").Member("Value")));
        yield return Cs.Var(Before + range, start);
        yield return Cs.Var(At + range, Cs.Literal(0));
        yield return Cs.Var(Feed + range, Cs.Literal(0));
        var holding = Cs.Binary(
            CsOperator.AndAlso, Cs.Id(Holds + range), Cs.Binary(CsOperator.NotEqual, limit, Cs.Literal(0)));
        yield return Cs.If(
            Cs.Binary(CsOperator.OrElse, keeps, holding),
            Cs.Body(Cs.Statement(
                Cs.Id(Ring + range).Member(RangeRingType.Take).Call(NodeFactory.Ref(Slot(shape, range))))));
    }

    private static CsExpression Slot(ChainShape shape, int range) =>
        RangeRingType.SlotOf(shape.Element(range), range);

    // One element of the source in phase 0, or of the ring the phase names; a phase that ends passes to the next.
    private static IEnumerable<CsStatement> Pulling(ChainShape shape, bool windowed)
    {
        foreach (var range in shape.RangeLinks)
        {
            yield return Cs.Local(
                shape.Element(range), Entry + range, NodeFactory.NullForgiving(NodeFactory.Default()));
        }

        yield return Cs.Local(
            shape.Element(0), FusedLoop.Item, NodeFactory.NullForgiving(NodeFactory.Default()));
        var room = Partitions(shape)
            .Select(link => (CsExpression)Cs.Binary(
                CsOperator.OrElse,
                Cs.Binary(CsOperator.GreaterThan, Cs.Id(Phase), Cs.Literal(link)),
                Cs.Binary(CsOperator.NotEqual, Cs.Id(Left + link), Cs.Literal(0))))
            .Aggregate((all, one) => Cs.Binary(CsOperator.AndAlso, all, one));
        yield return Cs.Var(Room, room);
        yield return Flag(Pulled);
        yield return Cs.If(
            Cs.Binary(CsOperator.Equal, Cs.Id(Phase), Cs.Literal(0)),
            Cs.Body(Root(shape, windowed)));
        foreach (var range in shape.RangeLinks)
        {
            yield return Fed(range);
        }

        var next = shape.RangeLinks.Select(range => Cs.If(
            Cs.Binary(
                CsOperator.AndAlso,
                Cs.Binary(CsOperator.LessThan, Cs.Id(Phase), Cs.Literal(range + 1)),
                Cs.Id(Keeps + range)),
            Cs.Body(
                Set(Phase, range + 1),
                Cs.Statement(Cs.Assign(
                    Cs.Id(Feed + range),
                    Cs.Id(Ring + range).Member(RangeRingType.Feed).Call(Cs.Id(shape.Local(range))))),
                Cs.Continue())));
        yield return Cs.If(Cs.Unary(CsOperator.Not, Cs.Id(Pulled)), Cs.Body([.. next, Cs.Break()]));
    }

    private static CsStatement[] Root(ChainShape shape, bool windowed)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var item = Cs.Id(FusedLoop.Item);
        var room = Cs.Id(Room);
        if (!windowed && shape.Plan.Root != RootKind.Array)
        {
            var enumerator = Cs.Id(Enumerator);
            var moved = Cs.Binary(CsOperator.AndAlso, room, enumerator.Member("MoveNext").Call());
            return
            [
                Cs.If(moved, Cs.Body(
                    Cs.Statement(Cs.Assign(item, enumerator.Member("Current"))), Set(Pulled, true))),
            ];
        }

        var position = Cs.Id(Position);
        var length = items.Member(shape.Plan.Root == RootKind.Array ? "Length" : "Count");
        CsExpression inside = Cs.Binary(CsOperator.LessThan, position, length);
        if (windowed)
        {
            var within = Cs.Binary(CsOperator.LessThanOrEqual, position, Cs.Id(WindowBounds.Max));
            inside = Cs.Binary(CsOperator.AndAlso, within, inside);
        }

        return
        [
            Cs.If(Cs.Binary(CsOperator.AndAlso, room, inside), Cs.Body(
                Cs.Statement(Cs.Assign(item, NodeFactory.Index(items, Cs.PostIncrement(position)))),
                Set(Pulled, true))),
        ];
    }

    private static CsStatement Fed(int range)
    {
        var at = Cs.Id(At + range);
        var inside = Cs.Binary(CsOperator.LessThan, at, Cs.Id(Feed + range));
        var more = Cs.Binary(CsOperator.AndAlso, Cs.Id(Room), inside);
        return Cs.If(
            Cs.Binary(CsOperator.Equal, Cs.Id(Phase), Cs.Literal(range + 1)),
            Cs.Body(Cs.If(more, Cs.Body(
                Cs.Statement(Cs.Assign(
                    Cs.Id(Entry + range),
                    Cs.Id(Ring + range).Member(RangeRingType.At).Call(Cs.PostIncrement(at)))),
                Set(Pulled, true)))));
    }

    private static IEnumerable<CsStatement> Last(ChainShape shape)
    {
        var cuts = Cuts(shape);
        foreach (var cut in cuts)
        {
            yield return Cs.Local(
                shape.Element(cut), FullScanTerminal.Kept + cut, NodeFactory.NullForgiving(NodeFactory.Default()));
        }

        yield return Flag(FullScanTerminal.Found);
        CsStatement[] Kept(int cut, string current) =>
        [
            Cs.Statement(Cs.Assign(Cs.Id(FullScanTerminal.Kept + cut), Cs.Id(current))),
            Set(FullScanTerminal.Found, true),
        ];
        var body = new List<CsStatement>();
        var last = Between(shape, FusedLoop.Item, false, body, (stage, current) =>
            cuts.Contains(stage) ? Cs.If(Behind(stage), Cs.Body([.. Kept(stage, current), Cs.Continue()])) : null);
        body.AddRange(Kept(shape.Stages, last));
        foreach (var statement in Over(shape, body))
        {
            yield return statement;
        }

        var exit = TerminalExit.Of(shape);
        yield return Cs.If(
            Cs.Id(FullScanTerminal.Found), Cs.Body([.. FullScanTerminal.Carried(shape, cuts, exit)]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    // The maps behind the last link that takes elements out or numbers them, and the end of the chain.
    private static List<int> Cuts(ChainShape shape)
    {
        var after = Enumerable.Range(0, shape.Stages).Where(stage => Bars(shape, stage)).DefaultIfEmpty(-1).Last();
        return
        [
            .. Enumerable.Range(after + 1, shape.Stages - after - 1)
                .Where(stage => OperatorTraits.Maps(shape.Plan.Stages[stage].Operator)),
            shape.Stages,
        ];
    }

    // The count behind the last barrier is added to the number, so the walk ends at the element and maps it alone.
    private static IEnumerable<CsStatement> Counted(ChainShape shape)
    {
        var cuts = Cuts(shape);
        var indexed = shape.Plan.Terminal.Kind is TerminalKind.ElementAt or TerminalKind.ElementAtOrDefault;
        CsExpression index = indexed ? Cs.Id(ElementAtTerminal.IndexName(shape)) : Cs.Literal(0);
        var exit = TerminalExit.Of(shape);
        if (shape.Plan.Terminal.Kind == TerminalKind.Any)
        {
            exit = exit with { Answer = _ => [Cs.Return(Cs.Literal(true))] };
        }

        var target = Cs.Id(Target);
        CsStatement[] Hit(int cut, string current)
        {
            var hit = new List<CsStatement>();
            var value = FullScanTerminal.Selected(shape, cut..shape.Stages, current, "hit", hit);
            hit.AddRange(exit.Answer(Cs.Id(value)));
            return
            [
                Cs.If(Cs.Binary(CsOperator.Equal, target, Cs.Literal(0L)), Cs.Body([.. hit])),
                Cs.Statement(Cs.PostDecrement(target)),
                Cs.Continue(),
            ];
        }

        var body = new List<CsStatement>();
        var last = Between(shape, FusedLoop.Item, false, body, (stage, current) =>
            cuts.Contains(stage) ? Cs.If(Behind(stage), Cs.Body(Hit(stage, current))) : null);
        body.AddRange(Hit(shape.Stages, last));
        yield return Cs.Var(Target, NodeFactory.Cast(Cs.Type("long"), index));
        yield return Cs.Var(Span, Cs.Literal(long.MaxValue));
        foreach (var link in Partitions(shape))
        {
            yield return Cs.If(Cs.Binary(CsOperator.Equal, Cs.Id(Final), Cs.Literal(link)), Cs.Body(Joined(link)));
        }

        var inside = Cs.Binary(
            CsOperator.AndAlso,
            Cs.Binary(CsOperator.GreaterThanOrEqual, index, Cs.Literal(0)),
            Cs.Binary(
                CsOperator.AndAlso,
                Cs.Binary(CsOperator.LessThan, index, Cs.Id(Span)),
                Cs.Binary(CsOperator.LessThanOrEqual, target, Cs.Literal((long)int.MaxValue))));
        yield return Cs.If(inside, Cs.Body([.. Over(shape, body)]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    // The number is asked of what the count lets through; the skipped ones pass the count as the walk goes by them.
    private static CsStatement[] Joined(int link)
    {
        var pending = Cs.Id(Pending + link);
        var left = Cs.Id(Left + link);
        var both = Cs.Binary(CsOperator.Add, NodeFactory.Cast(Cs.Type("long"), left), pending);
        return
        [
            Cs.Statement(Cs.Assign(Cs.Id(Span), left)),
            Cs.Statement(Cs.Assign(Cs.Id(Target), Cs.Binary(CsOperator.Add, Cs.Id(Target), pending))),
            Cs.Statement(Cs.Assign(left, Clamped(both))),
            Cs.Statement(Cs.Assign(pending, Cs.Literal(0))),
        ];
    }

    private static CsExpression Behind(int cut) =>
        Cs.Binary(CsOperator.LessThanOrEqual, Cs.Id(Place), Cs.Literal(cut));

    private static CsStatement Flag(string name) => Cs.Var(name, Cs.Literal(false));

    private static CsStatement Set(string name, bool value) =>
        Cs.Statement(Cs.Assign(Cs.Id(name), Cs.Literal(value)));

    private static CsStatement Set(string name, int value) =>
        Cs.Statement(Cs.Assign(Cs.Id(name), Cs.Literal(value)));

    private static CsExpression Clamped(CsExpression value) =>
        NodeFactory.Cast(Cs.Type("int"), Math("Min", value, Cs.Literal((long)int.MaxValue)));

    private static CsExpression Math(string method, CsExpression left, CsExpression right) =>
        NodeFactory.TypeReference(Cs.Type("global::System.Math")).Member(method).Call(left, right);
}
