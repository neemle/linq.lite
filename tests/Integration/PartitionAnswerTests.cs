using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

// The answer and the walk of every partition state, and of every where state over one, written out per state class.
public sealed class PartitionAnswerTests
{
    private sealed record Row(
        TerminalKind Terminal,
        (TerminalEmission Emission, WalkForm OverList) Window,
        (TerminalEmission Emission, WalkForm OverList) SelectWindow,
        TerminalEmission SkipTake,
        TerminalEmission IteratorSelect,
        TerminalEmission Where,
        bool AsksTheSource = false);

    private static readonly Row[] Rows =
    [
        new(
            TerminalKind.Any,
            (TerminalEmission.AnyCheapLength, WalkForm.CountOnly),
            (TerminalEmission.AnyCheapLength, WalkForm.CountOnly),
            TerminalEmission.SkipTakeAny,
            TerminalEmission.IteratorSelectAny,
            TerminalEmission.AnyFirstPass,
            AsksTheSource: true),
        new(
            TerminalKind.First,
            (TerminalEmission.FirstFound, WalkForm.Index),
            (TerminalEmission.FirstFound, WalkForm.Index),
            TerminalEmission.SkipTakeFirst,
            TerminalEmission.IteratorSelectFirst,
            TerminalEmission.FirstFound,
            AsksTheSource: true),
        new(
            TerminalKind.FirstOrDefault,
            (TerminalEmission.FirstOrDefaultFound, WalkForm.Index),
            (TerminalEmission.FirstOrDefaultFound, WalkForm.Index),
            TerminalEmission.SkipTakeFirstOrDefault,
            TerminalEmission.IteratorSelectFirstOrDefault,
            TerminalEmission.FirstOrDefaultFound,
            AsksTheSource: true),
        new(
            TerminalKind.Last,
            (TerminalEmission.LastAtEnd, WalkForm.Index),
            (TerminalEmission.LastAtEnd, WalkForm.Index),
            TerminalEmission.SkipTakeLast,
            TerminalEmission.IteratorSelectLast,
            TerminalEmission.LastFullScan),
        new(
            TerminalKind.LastOrDefault,
            (TerminalEmission.LastOrDefaultAtEnd, WalkForm.Index),
            (TerminalEmission.LastOrDefaultAtEnd, WalkForm.Index),
            TerminalEmission.SkipTakeLastOrDefault,
            TerminalEmission.IteratorSelectLastOrDefault,
            TerminalEmission.LastOrDefaultFullScan),
        new(
            TerminalKind.FirstPredicate,
            (TerminalEmission.FirstMatch, WalkForm.LiveIndex),
            (TerminalEmission.FirstMatch, WalkForm.LiveIndex),
            TerminalEmission.FirstMatch,
            TerminalEmission.FirstMatch,
            TerminalEmission.FirstMatch),
        new(
            TerminalKind.FirstOrDefaultPredicate,
            (TerminalEmission.FirstOrDefaultMatch, WalkForm.LiveIndex),
            (TerminalEmission.FirstOrDefaultMatch, WalkForm.LiveIndex),
            TerminalEmission.FirstOrDefaultMatch,
            TerminalEmission.FirstOrDefaultMatch,
            TerminalEmission.FirstOrDefaultMatch),
        new(
            TerminalKind.LastPredicate,
            (TerminalEmission.WindowLastMatch, WalkForm.Index),
            (TerminalEmission.LastMatch, WalkForm.LiveIndex),
            TerminalEmission.LastMatch,
            TerminalEmission.LastMatch,
            TerminalEmission.LastMatch),
        new(
            TerminalKind.LastOrDefaultPredicate,
            (TerminalEmission.WindowLastOrDefaultMatch, WalkForm.Index),
            (TerminalEmission.LastOrDefaultMatch, WalkForm.LiveIndex),
            TerminalEmission.LastOrDefaultMatch,
            TerminalEmission.LastOrDefaultMatch,
            TerminalEmission.LastOrDefaultMatch),
        new(
            TerminalKind.Single,
            (TerminalEmission.WindowSingle, WalkForm.Index),
            (TerminalEmission.SingleElement, WalkForm.LiveIndex),
            TerminalEmission.SingleElement,
            TerminalEmission.SingleElement,
            TerminalEmission.SingleElement),
        new(
            TerminalKind.SingleOrDefault,
            (TerminalEmission.WindowSingleOrDefault, WalkForm.Index),
            (TerminalEmission.SingleOrDefaultElement, WalkForm.LiveIndex),
            TerminalEmission.SingleOrDefaultElement,
            TerminalEmission.SingleOrDefaultElement,
            TerminalEmission.SingleOrDefaultElement),
        new(
            TerminalKind.SinglePredicate,
            (TerminalEmission.SingleMatch, WalkForm.LiveIndex),
            (TerminalEmission.SingleMatch, WalkForm.LiveIndex),
            TerminalEmission.SingleMatch,
            TerminalEmission.SingleMatch,
            TerminalEmission.SingleMatch),
        new(
            TerminalKind.SingleOrDefaultPredicate,
            (TerminalEmission.SingleOrDefaultMatch, WalkForm.LiveIndex),
            (TerminalEmission.SingleOrDefaultMatch, WalkForm.LiveIndex),
            TerminalEmission.SingleOrDefaultMatch,
            TerminalEmission.SingleOrDefaultMatch,
            TerminalEmission.SingleOrDefaultMatch),
        new(
            TerminalKind.ElementAt,
            (TerminalEmission.ElementAtIndexed, WalkForm.Index),
            (TerminalEmission.ElementAtIndexed, WalkForm.Index),
            TerminalEmission.SkipTakeElementAt,
            TerminalEmission.IteratorSelectElementAt,
            TerminalEmission.ElementAtCounted,
            AsksTheSource: true),
        new(
            TerminalKind.ElementAtOrDefault,
            (TerminalEmission.ElementAtOrDefaultIndexed, WalkForm.Index),
            (TerminalEmission.ElementAtOrDefaultIndexed, WalkForm.Index),
            TerminalEmission.SkipTakeElementAtOrDefault,
            TerminalEmission.IteratorSelectElementAtOrDefault,
            TerminalEmission.ElementAtOrDefaultCounted,
            AsksTheSource: true),
        new(
            TerminalKind.Contains,
            (TerminalEmission.WindowContains, WalkForm.Span),
            (TerminalEmission.MappedWindowContains, WalkForm.Index),
            TerminalEmission.ContainsValue,
            TerminalEmission.ContainsValue,
            TerminalEmission.ContainsValue),
        new(
            TerminalKind.ToArray,
            (TerminalEmission.WindowToArray, WalkForm.Span),
            (TerminalEmission.MappedWindowToArray, WalkForm.Index),
            TerminalEmission.FusedToArray,
            TerminalEmission.FusedToArray,
            TerminalEmission.FusedToArray),
        new(
            TerminalKind.Min,
            (TerminalEmission.FusedMin, WalkForm.LiveIndex),
            (TerminalEmission.FusedMin, WalkForm.LiveIndex),
            TerminalEmission.FusedMin,
            TerminalEmission.FusedMin,
            TerminalEmission.FusedMin),
        new(
            TerminalKind.Max,
            (TerminalEmission.FusedMax, WalkForm.LiveIndex),
            (TerminalEmission.FusedMax, WalkForm.LiveIndex),
            TerminalEmission.FusedMax,
            TerminalEmission.FusedMax,
            TerminalEmission.FusedMax),
        new(
            TerminalKind.Aggregate,
            (TerminalEmission.FusedAggregate, WalkForm.LiveIndex),
            (TerminalEmission.FusedAggregate, WalkForm.LiveIndex),
            TerminalEmission.FusedAggregate,
            TerminalEmission.FusedAggregate,
            TerminalEmission.FusedAggregate),
        new(
            TerminalKind.AggregateSeed,
            (TerminalEmission.FusedAggregateSeed, WalkForm.LiveIndex),
            (TerminalEmission.FusedAggregateSeed, WalkForm.LiveIndex),
            TerminalEmission.FusedAggregateSeed,
            TerminalEmission.FusedAggregateSeed,
            TerminalEmission.FusedAggregateSeed),
        new(
            TerminalKind.AggregateSelector,
            (TerminalEmission.FusedAggregateSelector, WalkForm.LiveIndex),
            (TerminalEmission.FusedAggregateSelector, WalkForm.LiveIndex),
            TerminalEmission.FusedAggregateSelector,
            TerminalEmission.FusedAggregateSelector,
            TerminalEmission.FusedAggregateSelector),
    ];

    private static readonly UnitKind[] Kinds =
    [
        UnitKind.IListSkipTake, UnitKind.IListSkipTakeSelect, UnitKind.IEnumerableSkipTake, UnitKind.IteratorSelect,
        UnitKind.IEnumerableWhere, UnitKind.IEnumerableWhereSelect,
    ];

    public static TheoryData<TerminalKind> Terminals => [.. Rows.Select(row => row.Terminal)];

    [Theory]
    [MemberData(nameof(Terminals))]
    public void EveryStateOfTheFamilyAnswersAsItsReferenceClassDoes(TerminalKind terminal)
    {
        var row = Rows.Single(written => written.Terminal == terminal);
        // A state over a wrapper is answered by the wrapper's own walk (LINQ-269).
        var states = TableStates.All.Where(state => Kinds.Contains(state.Kind) && !state.HasWrapper).ToList();

        Assert.Equal(Kinds.Order(), states.Select(state => state.Kind).Distinct().Order());
        Assert.All(states, state => Assert.Equal(
            (state.Name, Emission(row, state.Kind), Walk(row, state)),
            (state.Name, state.Answer(terminal), state.Walk(terminal))));
    }

    private static TerminalEmission? Emission(Row row, UnitKind kind) => kind switch
    {
        UnitKind.IListSkipTake => row.Window.Emission,
        UnitKind.IListSkipTakeSelect => row.SelectWindow.Emission,
        UnitKind.IEnumerableSkipTake => row.SkipTake,
        UnitKind.IteratorSelect => row.IteratorSelect,
        _ => row.Where,
    };

    private static WalkForm Walk(Row row, UnitState state) => (state.Kind, row.AsksTheSource) switch
    {
        _ when OverArray(state) => WalkForm.Array,
        (UnitKind.IListSkipTake, _) => row.Window.OverList,
        (UnitKind.IListSkipTakeSelect, _) => row.SelectWindow.OverList,
        (UnitKind.IEnumerableSkipTake, true) => Asked(state.Source!),
        (UnitKind.IteratorSelect, true) => Asked(state.Source!.Source!),
        _ => Pulled(state),
    };

    // Only the where classes of the list root scan its span to an element; every other source is enumerated.
    private static WalkForm Asked(UnitState source) =>
        source.Kind is UnitKind.ListWhere or UnitKind.ListWhereSelect ? WalkForm.Span : Pulled(source);

    private static WalkForm Pulled(UnitState state) =>
        state.Window is null ? WalkForm.Enumerator : WalkForm.LiveIndex;

    private static bool OverArray(UnitState state) => state.Source is { } source
        ? OverArray(source)
        : state.Name.StartsWith("Array", StringComparison.Ordinal);
}
