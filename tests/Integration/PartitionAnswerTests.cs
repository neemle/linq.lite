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
        var states = TableStates.All.Where(state => Kinds.Contains(state.Kind)).ToList();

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
