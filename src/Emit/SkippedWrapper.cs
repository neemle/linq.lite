using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Skip and Take over Append, Prepend or Concat: the reference's IEnumerableSkipTakeIterator, which asks the wrapper.
internal static class SkippedWrapper
{
    private const string Target = "target";
    private const string Total = "total";
    private const string Picked = "picked";
    private const string Found = "found";
    private const string Kept = "kept";

    private const int StopsAtACheapCountMajor = 11;

    private static readonly HashSet<TerminalEmission> Firsts =
    [
        TerminalEmission.SkipTakeAny,
        TerminalEmission.SkipTakeFirst,
        TerminalEmission.SkipTakeFirstOrDefault,
        TerminalEmission.IteratorSelectAny,
        TerminalEmission.IteratorSelectFirst,
        TerminalEmission.IteratorSelectFirstOrDefault,
    ];

    private static readonly HashSet<TerminalEmission> Places =
    [
        TerminalEmission.SkipTakeElementAt,
        TerminalEmission.SkipTakeElementAtOrDefault,
        TerminalEmission.IteratorSelectElementAt,
        TerminalEmission.IteratorSelectElementAtOrDefault,
    ];

    private static readonly HashSet<TerminalEmission> Lasts =
    [
        TerminalEmission.SkipTakeLast,
        TerminalEmission.SkipTakeLastOrDefault,
        TerminalEmission.IteratorSelectLast,
        TerminalEmission.IteratorSelectLastOrDefault,
    ];

    public static bool Asks(ChainShape shape) => shape.SkipsAWrapper && shape.Emission is { } emission
        && (emission == TerminalEmission.SkipTakeCount
            || Firsts.Contains(emission) || Places.Contains(emission) || Lasts.Contains(emission));

    public static int CountedFrom(ChainShape shape, PartitionGroup group)
    {
        if (!shape.SkipsAWrapper)
        {
            return group.Position;
        }

        var behind = group.Position;
        while (behind > 0 && (shape.Dropped(behind - 1)
            || OperatorTraits.Maps(shape.Plan.Stages[behind - 1].Operator)))
        {
            behind--;
        }

        return behind > 0 && (shape.IsItem(behind - 1) || shape.IsSequence(behind - 1)) ? behind : group.Position;
    }

    public static ChainShape Trimmed(ChainShape leaf)
    {
        var end = leaf.Plan.Stages.Length;
        while (leaf.Dropped(end - 1))
        {
            end--;
        }

        return end < leaf.Plan.Stages.Length && leaf.State is { HasWrapper: true, SkipsAWrapper: false }
            ? leaf.Before(end, leaf.Plan.Terminal.Kind)
            : leaf;
    }

    public static IEnumerable<CsStatement> Statements(
        ChainShape shape,
        TerminalExit exit,
        Func<ChainShape, TerminalExit, IEnumerable<CsStatement>> looped)
    {
        var emission = shape.Emission!.Value;
        return emission == TerminalEmission.SkipTakeCount ? Counted(shape, exit)
            : Firsts.Contains(emission) ? First(shape, exit)
            : Places.Contains(emission) ? At(shape, exit)
            : Lasts.Contains(emission) ? Last(shape, exit)
            : looped(shape, exit);
    }

    private static IEnumerable<CsStatement> Counted(ChainShape shape, TerminalExit exit)
    {
        var (_, position) = Wrapped(shape);
        var counting = shape.Without(shape.Groups[^1].Links).Before(position, TerminalKind.Count);
        var math = NodeFactory.TypeReference(Cs.Type("global::System.Math"));
        var skipped = exit with
        {
            Answer = count =>
            {
                var past = Arithmetic.Difference(count, Lower(shape));
                var left = math.Member("Max").Call(past, Cs.Literal(0L));
                return exit.Answer(Arithmetic.Narrowed(left));
            },
        };
        CsStatement[] held = counting.KeepsRoot ? [] : [DeadSkip.Items(counting, Cs.Id(DeadSkip.Root))];
        return held.Concat(TerminalBuilder.Answer(counting, skipped));
    }

    private static IEnumerable<CsStatement> First(ChainShape shape, TerminalExit exit)
    {
        var found = shape.Plan.Terminal.Kind == TerminalKind.Any
            ? exit with { Answer = _ => exit.Answer(Cs.Literal(true)) }
            : exit;
        var lower = Lower(shape);
        var guard = Cs.Binary(
            CsOperator.AndAlso,
            Cs.Binary(CsOperator.LessThanOrEqual, lower, Upper(shape)),
            Cs.Binary(CsOperator.LessThanOrEqual, lower, Cs.Literal(int.MaxValue)));
        return Placed(shape, guard, lower, found);
    }

    private static IEnumerable<CsStatement> At(ChainShape shape, TerminalExit exit)
    {
        var index = Cs.Id(ElementAtTerminal.IndexName(shape));
        var lower = Lower(shape);
        var place = Arithmetic.Sum(lower, index);
        var inside = Cs.Binary(
            CsOperator.AndAlso,
            Cs.Binary(CsOperator.GreaterThanOrEqual, index, Cs.Literal(0)),
            Cs.Binary(CsOperator.LessThanOrEqual, index, Arithmetic.Difference(Upper(shape), lower)));
        var guard = Cs.Binary(
            CsOperator.AndAlso, inside, Cs.Binary(CsOperator.LessThanOrEqual, place, Cs.Literal(int.MaxValue)));
        return Placed(shape, guard, place, exit);
    }

    private static IEnumerable<CsStatement> Placed(
        ChainShape shape,
        CsExpression guard,
        CsExpression place,
        TerminalExit exit)
    {
        var (bare, position) = Wrapped(shape);
        var name = Named(shape, Target);
        var tried = PartPlaces.At(
            bare, position, Cs.Id(name), value => Mapped(bare, position, value, exit.Answer));
        var target = NodeFactory.Int(name, Arithmetic.Narrowed(place));
        yield return Cs.If(guard, Cs.Body([target, .. tried.Statements]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Last(ChainShape shape, TerminalExit exit)
    {
        var (bare, position) = Wrapped(shape);
        if (bare.StateAt(position)!.CheapCount)
        {
            var missing = shape.Plan.Terminal.LinqMajor >= StopsAtACheapCountMajor ? exit.Missing : [];
            CsStatement[] counted = [Cs.Block([.. Asked(shape, bare, position, exit)]), .. missing];
            var once = CutsOnce(shape);
            foreach (var statement in once is null ? counted : [Cs.If(once, Cs.Body(counted))])
            {
                yield return statement;
            }

            if (once is null && missing.Count > 0)
            {
                yield break;
            }
        }

        yield return Cs.Block(
        [
            DeadSkip.Items(shape, Cs.Id(DeadSkip.Root)),
            .. Walked(shape, bare, position, exit),
        ]);
    }

    private static CsExpression? CutsOnce(ChainShape shape)
    {
        var links = shape.Groups[^1].Links;
        var skips = links.TakeWhile(link => shape.Plan.Stages[link].Operator != OperatorKind.Take).ToList();
        if (skips.Count == links.Count)
        {
            return Cs.Binary(CsOperator.LessThanOrEqual, Lower(shape), Cs.Literal(int.MaxValue));
        }

        if (skips.Count == 0)
        {
            return null;
        }

        var last = links.Skip(skips.Count + 1).All(link => shape.Plan.Stages[link].Operator != OperatorKind.Take)
            ? Upper(shape)
            : FirstTaken(shape, skips, links[skips.Count]);
        return Cs.Binary(CsOperator.LessThanOrEqual, last, Cs.Literal((long)int.MaxValue));
    }

    private static CsExpression FirstTaken(ChainShape shape, IReadOnlyList<int> skips, int take)
    {
        var math = NodeFactory.TypeReference(Cs.Type("global::System.Math"));
        var end = skips.Aggregate(
            Arithmetic.Converted("long", Cs.Id(shape.Local(take))),
            (sum, skip) => Arithmetic.Sum(sum, math.Member("Max").Call(Cs.Id(shape.Local(skip)), Cs.Literal(0))));
        return Arithmetic.Difference(end, Cs.Literal(1));
    }

    private static IEnumerable<CsStatement> Asked(
        ChainShape shape,
        ChainShape bare,
        int position,
        TerminalExit exit)
    {
        var (counting, whole) = WrappedTerminal.Cheap(bare.Before(position, TerminalKind.Count));
        var totalled = Named(shape, Total);
        var total = Cs.Id(totalled);
        var upper = Upper(shape);
        IEnumerable<CsStatement> Answered(CsExpression value) => Mapped(bare, position, value, exit.Answer);
        var last = Finished(PartEnds.Last(bare, position, Answered), exit);
        var name = Named(shape, Target);
        var target = NodeFactory.Int(name, Arithmetic.Narrowed(upper));
        var at = Finished(PartPlaces.At(bare, position, Cs.Id(name), Answered), exit);
        var all = Cs.Binary(CsOperator.LessThanOrEqual, total, upper);
        CsStatement[] sized = [.. counting];
        CsStatement[] counted = sized.Length == 0
            ? [NodeFactory.Int(totalled, whole)]
            : [NodeFactory.Int(totalled, Cs.Literal(0)), Cs.Block([.. sized, Cs.Statement(Cs.Assign(total, whole))])];
        return
        [
            .. counted,
            Cs.If(
                Cs.Binary(CsOperator.GreaterThan, total, Lower(shape)),
                Cs.Body(Cs.If(all, Cs.Body([.. last]), Cs.Block([target, .. at])))),
        ];
    }

    private static IEnumerable<CsStatement> Walked(
        ChainShape shape,
        ChainShape bare,
        int position,
        TerminalExit exit)
    {
        var (found, kept) = (Named(shape, Found), Named(shape, Kept));
        yield return Cs.Local(Cs.Type("bool"), found, Cs.Literal(false));
        yield return Cs.Local(shape.Element(position), kept, NodeFactory.NullForgiving(NodeFactory.Default()));
        foreach (var statement in SegmentWalk.Over(shape, position, false, current =>
        [
            .. SkipTakeLoop.Stage(shape, position),
            Cs.Statement(Cs.Assign(Cs.Id(kept), Cs.Id(current))),
            Cs.Statement(Cs.Assign(Cs.Id(found), Cs.Literal(true))),
        ]))
        {
            yield return statement;
        }

        yield return Cs.If(Cs.Id(found), Cs.Body([.. Mapped(bare, position, Cs.Id(kept), exit.Answer)]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Mapped(
        ChainShape bare,
        int position,
        CsExpression value,
        Func<CsExpression, IEnumerable<CsStatement>> answer)
    {
        var picked = Picked + position;
        var body = new List<CsStatement> { Cs.Local(bare.Element(position), picked, value) };
        var current = FusedLoop.Between(bare, position..bare.Stages, picked, false, body);
        return [Cs.Block([.. body, .. answer(Cs.Id(current))])];
    }

    private static IEnumerable<CsStatement> Finished(PartTry tried, TerminalExit exit) =>
        tried.Always ? tried.Statements : tried.Statements.Concat(exit.Missing);

    private static (ChainShape Bare, int Position) Wrapped(ChainShape shape)
    {
        var group = shape.Groups[^1];
        return (shape.Unskipped(group.Links), CountedFrom(shape, group));
    }

    private static CsExpression Lower(ChainShape shape) => Cs.Id(Named(shape, SkipTakeBounds.Lower));

    private static CsExpression Upper(ChainShape shape) => Cs.Id(Named(shape, SkipTakeBounds.Upper));

    private static string Named(ChainShape shape, string stem) => shape.Groups[^1].Named(stem);
}
