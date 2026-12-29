using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// Where the compact library builds the same windows and iterators over a range, one body answers for both modes.
internal static class SizeOptRange
{
    private static readonly HashSet<TerminalKind> Folding =
    [
        TerminalKind.Count, TerminalKind.Sum, TerminalKind.Min, TerminalKind.Max, TerminalKind.Aggregate,
        TerminalKind.AggregateSeed, TerminalKind.AggregateSelector, TerminalKind.CountPredicate,
        TerminalKind.AnyPredicate, TerminalKind.AllPredicate,
    ];

    private static readonly HashSet<TerminalKind> Spanned =
    [
        TerminalKind.Any, TerminalKind.First, TerminalKind.FirstOrDefault, TerminalKind.ElementAt,
        TerminalKind.ElementAtOrDefault,
    ];

    public static bool Alike(ChainPlan plan)
    {
        var stages = plan.Stages.ToArray();
        return Reached(plan, stages)
            && (stages.Any(stage => stage.Operator == OperatorKind.Select)
                ? Folds(plan, stages)
                : Walks(plan, stages));
    }

    // Past int.MaxValue the default terminal answers without a walk, the compact one still walks the filtered source.
    public static bool PassesAFarRange(ChainPlan plan) =>
        plan.Terminal.Kind is TerminalKind.Any or TerminalKind.First or TerminalKind.FirstOrDefault
        && plan.Stages.SkipWhile(stage => stage.Operator != OperatorKind.Where)
            .SkipWhile(stage => stage.Operator != OperatorKind.Skip)
            .Any(stage => stage.ArgumentKind == ArgumentKind.Range);

    private static bool Reached(ChainPlan plan, Stage[] stages) =>
        !plan.Views && plan.Root is RootKind.Array or RootKind.List && stages.All(Read);

    private static bool Read(Stage stage) =>
        PartitionGroup.Partitions(stage) || stage.Operator is OperatorKind.Where or OperatorKind.Select;

    private static bool Folds(ChainPlan plan, Stage[] stages)
    {
        var mapped = Array.FindIndex(stages, stage => stage.Operator == OperatorKind.Select);
        return Folding.Contains(plan.Terminal.Kind) && !stages.Skip(mapped).Any(PartitionGroup.Partitions)
            && (plan.Terminal.Kind != TerminalKind.Count || !Filtered(stages));
    }

    private static bool Walks(ChainPlan plan, Stage[] stages) => !Filtered(stages)
        || (plan.Terminal.Kind != TerminalKind.ToList
            && (plan.Terminal.Kind != TerminalKind.Count || plan.Root == RootKind.Array)
            && !ScansAChangedList(plan, stages));

    private static bool ScansAChangedList(ChainPlan plan, Stage[] stages) => plan.Root == RootKind.List
        && Spanned.Contains(plan.Terminal.Kind) && Filtered([.. stages.TakeWhile(IsNotACount)]);

    private static bool IsNotACount(Stage stage) => !PartitionGroup.Partitions(stage);

    private static bool Filtered(Stage[] stages) => stages.Any(stage => stage.Operator == OperatorKind.Where);
}
