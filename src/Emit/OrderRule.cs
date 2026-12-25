using System.Collections.Generic;

namespace LinqLite.Emit;

// The ordered iterators of System.Linq over an array or list state, and what reads them: a Select, a Where.
internal sealed class OrderRule : IUnitRule
{
    public const int Sorted = 0;

    public const int Windowed = 1;

    public const int Selected = 2;

    public const int Filtered = 3;

    private const string Phase = "phase";

    private const string Keys = "keys";

    private const int MostKeys = 4;

    private static readonly HashSet<UnitKind> Arrays =
    [
        UnitKind.ArrayRoot, UnitKind.ArrayWhere, UnitKind.ArraySelect, UnitKind.ArrayWhereSelect,
        UnitKind.ArrayIEnumerableWhere, UnitKind.ArrayIEnumerableWhereSelect,
    ];

    private static readonly HashSet<UnitKind> Lists =
    [
        UnitKind.ListRoot, UnitKind.ListWhere, UnitKind.ListSelect, UnitKind.ListWhereSelect,
        UnitKind.ListIEnumerableWhere, UnitKind.ListIEnumerableWhereSelect,
    ];

    private static readonly HashSet<TerminalKind> Answered =
    [
        TerminalKind.Count, TerminalKind.CountPredicate, TerminalKind.Any, TerminalKind.AnyPredicate,
        TerminalKind.AllPredicate, TerminalKind.First, TerminalKind.FirstOrDefault, TerminalKind.FirstPredicate,
        TerminalKind.FirstOrDefaultPredicate, TerminalKind.Last, TerminalKind.LastOrDefault,
        TerminalKind.LastPredicate, TerminalKind.LastOrDefaultPredicate, TerminalKind.ElementAt,
        TerminalKind.ElementAtOrDefault, TerminalKind.Contains, TerminalKind.ToArray, TerminalKind.ToList,
    ];

    public static UnitEdge? Opened(UnitState state, OperatorKind op) =>
        OperatorTraits.Refines(op) ? Refined(state)
        : OperatorTraits.Windows(op) ? Narrowed(state)
        : OperatorTraits.Orders(op) && (Arrays.Contains(state.Kind) || Lists.Contains(state.Kind))
            ? new UnitEdge(UnitTable.OrderedOver(state, Sorted, 1))
            : null;

    public static UnitParameter InPhase(int phase) => new(Phase, phase);

    public static UnitParameter Keyed(int keys) => new(Keys, keys);

    public static int PhaseOf(UnitState state) => state.Parameters[0].Value;

    private static int KeysOf(UnitState state) => state.Parameters[1].Value;

    // A further key refines an ordering nothing was read from yet; the scans of its levels grow with their number.
    private static UnitEdge? Refined(UnitState state) =>
        state.Kind == UnitKind.Ordered && PhaseOf(state) == Sorted && KeysOf(state) < MostKeys
            ? new UnitEdge(UnitTable.OrderedOver(state.Source!, Sorted, KeysOf(state) + 1))
            : null;

    private static UnitEdge? Narrowed(UnitState state) =>
        state.Kind == UnitKind.Ordered && PhaseOf(state) is Sorted or Windowed
            ? new UnitEdge(UnitTable.OrderedOver(state.Source!, Windowed, KeysOf(state)))
            : null;

    public string? ReferenceClass(UnitState state) => PhaseOf(state) switch
    {
        Windowed => "SkipTakeOrderedIterator",
        Selected => "IteratorSelectIterator",
        Filtered => "IEnumerableWhereIterator",
        _ => "OrderedIterator",
    };

    public UnitEdge? Next(UnitState state, OperatorKind op) => op switch
    {
        OperatorKind.Where => new UnitEdge(UnitTable.OrderedOver(state.Source!, Filtered, KeysOf(state))),
        OperatorKind.Select => new UnitEdge(UnitTable.OrderedOver(
            state.Source!, PhaseOf(state) == Filtered ? Filtered : Selected, KeysOf(state))),
        _ => null,
    };

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) => Answered.Contains(terminal)
        ? EmissionWalks.Cell(
            UnitRows.Enumerated[terminal],
            Arrays.Contains(state.Source!.Kind) ? WalkForm.Array : WalkForm.Enumerator)
        : null;
}
