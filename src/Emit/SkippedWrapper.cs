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

    // The terminals that ask the wrapper itself, which reads its root and not the items of a walk.
    public static bool Asks(ChainShape shape) => shape.SkipsAWrapper && shape.Emission is { } emission
        && (emission == TerminalEmission.SkipTakeCount
            || Firsts.Contains(emission) || Places.Contains(emission) || Lasts.Contains(emission));

    // Counters stand at the first Skip or Take; a Select written right behind the last Append, Prepend or Concat is
    // taken outside the skip-take, as IteratorSelect.Skip of the reference takes it.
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

    // Skips of nothing at the end of a chain over a wrapper: the reference hands on the wrapper itself.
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

    // With no Take the reference counts the wrapper and subtracts what is skipped.
    private static IEnumerable<CsStatement> Counted(ChainShape shape, TerminalExit exit)
    {
        var (_, position) = Wrapped(shape);
        var counting = shape.Without(shape.Groups[^1].Links).Before(position, TerminalKind.Count);
        var math = NodeFactory.TypeReference(Cs.Type("global::System.Math"));
        var skipped = exit with
        {
            Answer = count =>
            {
                var past = Cs.Binary(CsOperator.Subtract, count, Lower(shape));
                var left = math.Member("Max").Call(past, Cs.Literal(0L));
                return exit.Answer(NodeFactory.Cast(Cs.Type("int"), left));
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
        var place = Cs.Binary(CsOperator.Add, lower, index);
        var inside = Cs.Binary(
            CsOperator.AndAlso,
            Cs.Binary(CsOperator.GreaterThanOrEqual, index, Cs.Literal(0)),
            Cs.Binary(CsOperator.LessThanOrEqual, index, Cs.Binary(CsOperator.Subtract, Upper(shape), lower)));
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
        var tried = PartPlaces.At(
            bare, position, Cs.Id(Target), value => Mapped(bare, position, value, exit.Answer));
        var target = Cs.Var(Target, NodeFactory.Cast(Cs.Type("int"), place));
        yield return Cs.If(guard, Cs.Body([target, .. tried.Statements]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    // With a cheap count the wrapper answers its own last element or the element at the last index, else a walk.
    private static IEnumerable<CsStatement> Last(ChainShape shape, TerminalExit exit)
    {
        var (bare, position) = Wrapped(shape);
        var cheap = bare.StateAt(position)!.CheapCount;
        if (cheap)
        {
            yield return Cs.Block([.. Asked(shape, bare, position, exit)]);
        }

        // Since .NET 11 a cheap count of no more than what is skipped is the answer; before it the wrapper is walked.
        if (cheap && shape.Plan.Terminal.LinqMajor >= StopsAtACheapCountMajor)
        {
            foreach (var statement in exit.Missing)
            {
                yield return statement;
            }

            yield break;
        }

        yield return Cs.Block(
        [
            DeadSkip.Items(shape, Cs.Id(DeadSkip.Root)),
            .. Walked(shape, bare, position, exit),
        ]);
    }

    private static IEnumerable<CsStatement> Asked(
        ChainShape shape,
        ChainShape bare,
        int position,
        TerminalExit exit)
    {
        var (counting, whole) = WrappedTerminal.Cheap(bare.Before(position, TerminalKind.Count));
        var total = Cs.Id(Total);
        var upper = Upper(shape);
        IEnumerable<CsStatement> Answered(CsExpression value) => Mapped(bare, position, value, exit.Answer);
        var last = Finished(PartEnds.Last(bare, position, Answered), exit);
        var target = Cs.Var(Target, NodeFactory.Cast(Cs.Type("int"), upper));
        var at = Finished(PartPlaces.At(bare, position, Cs.Id(Target), Answered), exit);
        var all = Cs.Binary(CsOperator.LessThanOrEqual, total, upper);
        // The count declares its own locals, which the parts asked below declare again: it stands in a block.
        CsStatement[] sized = [.. counting];
        CsStatement[] counted = sized.Length == 0
            ? [Cs.Var(Total, whole)]
            : [Cs.Var(Total, Cs.Literal(0)), Cs.Block([.. sized, Cs.Statement(Cs.Assign(total, whole))])];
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
        yield return Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false));
        yield return Cs.Local(shape.Element(position), Kept, NodeFactory.NullForgiving(NodeFactory.Default()));
        foreach (var statement in SegmentWalk.Over(shape, position, false, current =>
        [
            .. SkipTakeLoop.Stage(shape, position),
            Cs.Statement(Cs.Assign(Cs.Id(Kept), Cs.Id(current))),
            Cs.Statement(Cs.Assign(Cs.Id(Found), Cs.Literal(true))),
        ]))
        {
            yield return statement;
        }

        yield return Cs.If(Cs.Id(Found), Cs.Body([.. Mapped(bare, position, Cs.Id(Kept), exit.Answer)]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    // The maps a skip-take stands behind run on the answer alone.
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

    private static CsExpression Lower(ChainShape shape) => Cs.Id(shape.Groups[^1].Named(SkipTakeBounds.Lower));

    private static CsExpression Upper(ChainShape shape) => Cs.Id(shape.Groups[^1].Named(SkipTakeBounds.Upper));
}
