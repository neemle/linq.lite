using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// A terminal that loops over every element calls the lambdas alike whichever classes the links are made of.
internal static class SizeOptStreaming
{
    private static readonly HashSet<TerminalKind> Looping =
    [
        TerminalKind.Sum, TerminalKind.Min, TerminalKind.Max, TerminalKind.Aggregate, TerminalKind.AggregateSeed,
        TerminalKind.AggregateSelector, TerminalKind.CountPredicate, TerminalKind.AnyPredicate,
        TerminalKind.AllPredicate, TerminalKind.FirstPredicate, TerminalKind.FirstOrDefaultPredicate,
        TerminalKind.LastPredicate, TerminalKind.LastOrDefaultPredicate, TerminalKind.Single,
        TerminalKind.SingleOrDefault, TerminalKind.SinglePredicate, TerminalKind.SingleOrDefaultPredicate,
    ];

    public static bool Alike(ChainPlan plan) => Looping.Contains(plan.Terminal.Kind) && Streams(plan);

    public static bool Streams(ChainPlan plan) =>
        !plan.Views && plan.Root is RootKind.Array or RootKind.List && plan.Stages.All(Read);

    public static bool AlikeOverAWiderRead(ChainPlan plan) => plan.Root == RootKind.Array && Loops(plan);

    public static bool AlikeBehindAWrapper(ChainPlan plan)
    {
        var stages = plan.Stages.ToArray();
        var mapped = Array.FindIndex(stages, stage => stage.Operator == OperatorKind.Select);
        return mapped < 0
            || (Looping.Contains(plan.Terminal.Kind) && !stages.Skip(mapped).Any(PartitionGroup.Partitions));
    }

    private static bool Loops(ChainPlan plan) => Looping.Contains(plan.Terminal.Kind) && plan.Stages.All(Read);

    private static bool Read(Stage stage) => stage.OperandRoot != RootKind.Collection && stage.Operator
        is OperatorKind.Where or OperatorKind.Select or OperatorKind.Append or OperatorKind.Prepend
            or OperatorKind.Concat;
}
