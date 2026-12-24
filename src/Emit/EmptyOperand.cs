using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Concat of an empty array hands on the other side. Where no call of a lambda can tell that side from the wrapper
// with an empty part, the generated code walks the empty part and calls no method of System.Linq.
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

    // Left out: a bare List<T> as the other side, which System.Linq reads as a span with no version check, and a
    // Skip or Take behind the link, which a source of System.Linq answers by its own class.
    public static bool Walked(ChainShape shape, int link)
    {
        var stages = shape.Plan.Stages;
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

    // The cheap count of a source with lambdas runs none of them, its own Count runs them all; its own ToArray and
    // ToList are sized by that count, where the wrapper buffers or adds. The source alone answers as its own chain.
    public static IEnumerable<CsStatement> Beside(ChainShape shape, TerminalExit exit, IEnumerable<CsStatement> parted)
    {
        if (Alone(shape) is not { } source)
        {
            return parted;
        }

        var length = Cs.Id(shape.Local(shape.TerminalIndex - 1)).Member("Length");
        var none = Cs.Binary(CsOperator.Equal, length, Cs.Literal(0));
        // The source alone declares its own locals, so the answer over the parts stands in a block beside it.
        return [Cs.If(none, Cs.Body([.. TerminalBuilder.Answer(source, exit)])), Cs.Block([.. parted])];
    }

    // Left out: ToArray and ToList over a List<T> root, whose own chain reads a span the wrapper's body does not hold.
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

    // Where the walk of an empty part would not answer as the other side does, the terminal tests the length of the
    // operand and answers the chain without the link.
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

    public static bool Chooses(ChainShape shape, int link) => Choosable(shape) && Lone(shape, link)
        && (!Walked(shape, link) || Unsized(shape, link))
        && Answers(shape, shape.Excluding(link));

    public static IEnumerable<ChainShape> Arms(ChainShape shape) =>
        Chosen(shape) is { } link ? [shape, shape.Excluding(link)] : [shape];

    // A named carrier, a generated source and a range are left as they were; a dropped link has its own body.
    private static bool Choosable(ChainShape shape) => shape is
    {
        Compact: false, Ranged: false, Layered: false, Pulled: false, Stepped: false, ThroughInterface: false,
        Opened: false, Segmented: false, Upstream: null, Plan.Root: RootKind.Array or RootKind.List,
    }
        && !shape.DropsLinks && !shape.HasGeneratedOperands && shape.ShowsParts;

    // At the first link System.Linq hands the source itself on and allocates nothing: a lambda behind it has to pay
    // for the carrier.
    private static bool Lone(ChainShape shape, int link) => (link > 0 || shape.RunsLambdas)
        && IsArray(shape.Plan.Stages[link])
        && shape.Plan.Stages.Count(IsArray) == 1;

    private static bool IsArray(Stage stage) =>
        stage is { ArgumentKind: ArgumentKind.Sequence, OperandRoot: RootKind.Array };

    // ToArray and ToList the walk does not hand to the source alone: it is sized, or read as a span, by itself.
    private static bool Unsized(ChainShape shape, int link) => link == shape.TerminalIndex - 1
        && shape.Plan.Terminal.Kind is TerminalKind.ToArray or TerminalKind.ToList && Alone(shape) is null;

    // One body answers under both libraries, or the switch leaves the call to System.Linq.
    private static bool Answers(ChainShape shape, ChainShape without) => without.Emission is { } emission
        && EmissionRequirements.Met(emission, without.Plan)
        && (without.CheapLength || !shape.CheapLength)
        && !without.LeavesIndexedLists
        && (!shape.SizeOptimised.Mirrored || (shape.SizeOptimised.Terminal is null
            && without.SizeOptimised is { Mirrored: true, Terminal: null }));

    // One Concat with no further part behind it: with more the class over the parts differs in its cheap count.
    private static bool Alone(ChainShape shape, IReadOnlyList<Stage> after) =>
        shape.Plan.Stages.Count(stage => stage.ArgumentKind == ArgumentKind.Sequence) == 1
        && after.All(stage => stage.ArgumentKind == ArgumentKind.Delegate);

    // The terminals that ask the wrapper: each asks its parts as it would ask the source alone.
    private static bool Asked(ChainShape shape, int link, IReadOnlyList<Stage> after)
    {
        var lambdas = shape.RunsLambdas;
        return shape.Plan.Terminal.Kind switch
        {
            TerminalKind.Contains => true,
            // A Where over a bare source or a filter is walked from its end, over a wrapper from its start.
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
