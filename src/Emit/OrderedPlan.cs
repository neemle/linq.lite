using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The links of an ordered chain: before the ordering they make its buffer, behind it they read the sorted ones.
internal sealed record OrderedPlan(ChainShape Shape, int First, IReadOnlyList<OrderedLevel> Levels)
{
    public static OrderedPlan? Of(ChainShape shape)
    {
        var stages = shape.Plan.Stages.ToList();
        var first = stages.FindIndex(stage => OperatorTraits.Orders(stage.Operator));
        if (first < 0)
        {
            return null;
        }

        var levels = stages.Skip(first).TakeWhile(stage => OperatorTraits.Orders(stage.Operator))
            .Select((stage, at) => Level(shape, stage, first + at, shape.ElementText(first)));
        List<OrderedLevel> keys = [.. levels];
        var windows = stages.Skip(first + keys.Count).TakeWhile(stage => OperatorTraits.Windows(stage.Operator))
            .Count();
        return new OrderedPlan(shape, first, keys) { Windows = windows };
    }

    public int Windows { get; init; }

    public bool IsWindowed => Windows > 0;

    public IEnumerable<int> Narrowing => Enumerable.Range(First + Levels.Count, Windows);

    public CsType Element => Shape.Element(First);

    public CsType Result => Shape.Element(Shape.TerminalIndex);

    // The GroupBy whose groups the ordering gathers; -1 where it orders what the source holds.
    public int Grouped => Enumerable.Range(0, First)
        .Where(stage => GroupForm.Is(Shape.Plan.Stages[stage].Operator))
        .DefaultIfEmpty(-1)
        .First();

    // Whether the count to order is known only after the walk; behind a GroupBy the table counts it otherwise.
    public bool FiltersBefore => Enumerable.Range(Grouped + 1, First - Grouped - 1).Any(Filtering);

    public bool CountedByTheRoot => Grouped < 0 && !FiltersBefore;

    public string? Unnamed => Shape.Plan.Unwritten is { } name && Shape.Names(Shape.ElementText(First))
        ? name
        : null;

    public bool SelectsBehind => Behind.Any(stage => OperatorTraits.Maps(Shape.Plan.Stages[stage].Operator));

    public bool FiltersBehind => Behind.Any(Filtering);

    public int Past => First + Levels.Count + Windows;

    public bool Packed => Levels.Count == 1 && Levels[0].Packable;

    public bool Runs => Levels.Count == 1 && Levels[0].Order != SortKey.None;

    public bool HasWords => Runs && Levels[0].Order != SortKey.Money;

    public bool OverAnArray => Shape.Plan.Root == RootKind.Array;

    public CsExpression RootSize => Cs.Id(ChainShape.ItemsName).Member(OverAnArray ? "Length" : "Count");

    private IEnumerable<int> Behind => Enumerable.Range(Past, Shape.Stages - Past);

    private bool Filtering(int stage) => OperatorTraits.Filters(Shape.Plan.Stages[stage].Operator);

    private static string? Given(ChainShape shape, Stage stage, int at) =>
        stage.ArgumentKind == ArgumentKind.Comparer ? shape.Local(at)
        : stage.Rest.Any(argument => argument.Kind == ArgumentKind.Comparer) ? shape.RestLocal(at, 0)
        : null;

    private static OrderedLevel Level(ChainShape shape, Stage stage, int at, string element)
    {
        var identity = stage.Operator is OperatorKind.Order or OperatorKind.OrderDescending;
        var descending = stage.Operator
            is OperatorKind.OrderDescending or OperatorKind.OrderByDescending or OperatorKind.ThenByDescending;
        var packable = !identity && stage.Quiet && stage.Width == QuietWidth.Bits32;
        var key = identity ? element : stage.TypeArguments[1];
        var order = identity ? SortKey.None : stage.SortKey;
        return new OrderedLevel(at, descending, identity, key, packable, Given(shape, stage, at))
        {
            Order = order,
            Signed = stage.SignedKey,
        };
    }
}
