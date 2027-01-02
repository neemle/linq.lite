using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Concat of an empty array hands on the other side; where no lambda call tells, the empty part is walked instead.
internal static class EmptyOperand
{
    private static readonly TerminalKind[] Enumerating =
    [
        TerminalKind.Sum,
        TerminalKind.Min,
        TerminalKind.Max,
        TerminalKind.Aggregate,
        TerminalKind.AggregateSeed,
        TerminalKind.AggregateSelector,
        TerminalKind.CountPredicate,
        TerminalKind.AnyPredicate,
        TerminalKind.AllPredicate,
        TerminalKind.FirstPredicate,
        TerminalKind.FirstOrDefaultPredicate,
        TerminalKind.LastPredicate,
        TerminalKind.LastOrDefaultPredicate,
        TerminalKind.SinglePredicate,
        TerminalKind.SingleOrDefaultPredicate,
    ];

    public static bool Walked(ChainShape shape, int link)
    {
        var stages = shape.Plan.Stages;
        if (HandedStart.Covers(shape))
        {
            return link > 0 && stages[link].OperandRoot == RootKind.Array;
        }

        var array = shape.Plan.Root == RootKind.Array;
        var listless = array || (link > 0 && stages.Take(link).Any(IsLambda));
        var after = stages.Skip(link + 1).ToList();
        if (stages[link].OperandRoot != RootKind.Array || !listless || after.Any(PartitionGroup.Partitions))
        {
            return false;
        }

        return Enumerating.Contains(shape.Plan.Terminal.Kind)
            ? shape.RunsLambdas
            : Alone(shape, after) && Asked(shape, link, after);
    }

    public static IEnumerable<CsStatement> Beside(ChainShape shape, TerminalExit exit, IEnumerable<CsStatement> parted)
    {
        if (Alone(shape) is not { } source)
        {
            return parted;
        }

        var length = Cs.Id(shape.Local(shape.TerminalIndex - 1)).Member("Length");
        var none = Cs.Binary(CsOperator.Equal, length, Cs.Literal(0));
        return [Cs.If(none, Cs.Body([.. TerminalBuilder.Answer(source, exit)])), Cs.Block([.. parted])];
    }

    public static ChainShape? Alone(ChainShape shape)
    {
        var link = shape.TerminalIndex - 1;
        var kind = shape.Plan.Terminal.Kind;
        var held = kind == TerminalKind.Count
            || (kind is TerminalKind.ToArray or TerminalKind.ToList && shape.Plan.Root == RootKind.Array);
        return held && link > 0 && shape.IsSequence(link) && Walked(shape, link) && shape.StateAt(link)!.CheapCount
            && shape.Plan.Stages.Take(link).Any(IsLambda)
            ? shape.Before(link, kind)
            : null;
    }

    public static IEnumerable<CsStatement> Choosing(
        ChainShape shape,
        Func<ChainShape, IEnumerable<CsStatement>> answered)
    {
        if (Chosen(shape) is not { } link)
        {
            return answered(shape);
        }

        var without = shape.Excluding(link);
        var length = Cs.Id(shape.Local(link)).Member("Length");
        var none = Cs.Binary(CsOperator.Equal, length, Cs.Literal(0));
        return
        [
            Cs.If(
                none,
                Cs.Body([.. DeadSkip.Read(without), .. answered(without)]),
                Cs.Block([.. DeadSkip.Read(shape), .. answered(shape)])),
        ];
    }

    public static int? Chosen(ChainShape shape) => Enumerable.Range(0, shape.Plan.Stages.Length)
        .Where(link => Chooses(shape, link)).Select(link => (int?)link).FirstOrDefault();

    public static bool Chooses(ChainShape shape, int link) => !HandedStart.Covers(shape)
        && Choosable(shape, link) && Lone(shape, link)
        && (!Walked(shape, link) || Unsized(shape, link))
        && Answers(shape, shape.Excluding(link));

    public static IEnumerable<ChainShape> Arms(ChainShape shape) =>
    [
        .. FromEndChoice.Without(shape),
        .. DefaultedChoice.Without(shape),
        shape,
        .. Chosen(shape) is { } link ? new[] { shape.Excluding(link) } : [],
    ];

    private static bool Choosable(ChainShape shape, int link) => shape is
    {
        Compact: false, Ranged: false, Layered: false, Pulled: false, Stepped: false, ThroughInterface: false,
        Opened: false, Segmented: false, Upstream: null, Plan.Root: RootKind.Array or RootKind.List,
    }
        && !shape.DropsLinks && !shape.HasGeneratedOperands
        && (shape.ShowsParts || Handback.HandsAWindowBack(shape, link));

    private static bool Lone(ChainShape shape, int link) => (link > 0 || shape.RunsLambdas)
        && IsArray(shape.Plan.Stages[link])
        && shape.Plan.Stages.Count(IsArray) == 1;

    private static bool IsArray(Stage stage) =>
        stage is { ArgumentKind: ArgumentKind.Sequence, OperandRoot: RootKind.Array };

    private static bool Unsized(ChainShape shape, int link) => link == shape.TerminalIndex - 1
        && shape.Plan.Terminal.Kind is TerminalKind.ToArray or TerminalKind.ToList && Alone(shape) is null;

    private static bool Answers(ChainShape shape, ChainShape without) => without.Emission is { } emission
        && EmissionRequirements.Met(emission, without.Plan)
        && (without.CheapLength || !shape.CheapLength)
        && !without.LeavesIndexedLists
        && (!shape.SizeOptimised.Mirrored || (shape.SizeOptimised.Terminal is null
            && without.SizeOptimised is { Mirrored: true, Terminal: null }));

    private static bool Alone(ChainShape shape, IReadOnlyList<Stage> after) =>
        shape.Plan.Stages.Count(stage => stage.ArgumentKind == ArgumentKind.Sequence) == 1
        && after.All(stage => stage.ArgumentKind == ArgumentKind.Delegate);

    private static bool Asked(ChainShape shape, int link, IReadOnlyList<Stage> after)
    {
        var lambdas = shape.RunsLambdas;
        return shape.Plan.Terminal.Kind switch
        {
            TerminalKind.Contains => true,
            TerminalKind.Last or TerminalKind.LastOrDefault =>
                lambdas && !after.Any(stage => OperatorTraits.Filters(stage.Operator)),
            TerminalKind.ElementAt or TerminalKind.ElementAtOrDefault => lambdas
                && (shape.StateAt(link)!.CheapCount
                    || shape.Plan.Stages.Take(link).All(stage => OperatorTraits.Filters(stage.Operator))),
            _ => lambdas,
        };
    }

    private static bool IsLambda(Stage stage) => stage.ArgumentKind == ArgumentKind.Delegate;
}
