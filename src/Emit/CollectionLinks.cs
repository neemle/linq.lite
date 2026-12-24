using System.Linq;

namespace LinqLite.Emit;

// Links that stay System.Linq's: some over any other collection, and Concat with such an operand among other links.
internal static class CollectionLinks
{
    private static readonly TerminalKind[] OverAnOperand = [TerminalKind.Count, TerminalKind.Sum, TerminalKind.ToList];

    private static readonly OperatorKind[] Adding =
        [OperatorKind.Append, OperatorKind.Prepend, OperatorKind.Concat];

    // Another collection type takes one Append, Prepend or Concat, first and alone.
    public static bool Leaves(UnitState start, UnitState state, OperatorKind op) =>
        start.OverACollection && (state.IsWrapper || op == OperatorKind.TakeRange
            || (Adding.Contains(op) ? state != start : LeavesFrom(state, op)));

    private static bool LeavesFrom(UnitState state, OperatorKind op) => op is OperatorKind.Skip or OperatorKind.Take
        ? state.Kind is UnitKind.ListOpaqueSequence or UnitKind.ListIEnumerableSelect
        : OperatorTraits.Indexed(op) && state.Source is not null;

    public static int? OpenOperand(ChainPlan plan) =>
        plan.Stages.Length == 1 && (plan.Collection is not null || OverAnOperand.Contains(plan.Terminal.Kind))
            ? null
            : Enumerable.Range(0, plan.Stages.Length)
                .Where(link => plan.Stages[link].OperandRoot == RootKind.Collection)
                .Select(link => (int?)link)
                .FirstOrDefault();

    public static int? OpenPart(ChainPlan plan)
    {
        var parts = plan.TypeParameters.Length > 0 && plan.Collection is not null ? ChainParts.Of(plan).ToList() : [];
        return parts.Count > 1 ? parts[0].Stages.Length : null;
    }
}
