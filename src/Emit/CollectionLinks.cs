using System.Linq;

namespace LinqLite.Emit;

// Links that stay System.Linq's: some over any other collection, and Concat with such an operand among other links.
internal static class CollectionLinks
{
    private static readonly TerminalKind[] OverAnOperand = [TerminalKind.Count, TerminalKind.Sum, TerminalKind.ToList];

    public static bool Leaves(RootKind root, UnitState state, OperatorKind op) =>
        root is RootKind.Collection or RootKind.Listed && op switch
        {
            OperatorKind.Append or OperatorKind.Prepend or OperatorKind.Concat or OperatorKind.TakeRange => true,
            OperatorKind.Skip or OperatorKind.Take =>
                state.Kind is UnitKind.ListOpaqueSequence or UnitKind.ListIEnumerableSelect,
            _ => false,
        };

    public static int? OpenOperand(ChainPlan plan) =>
        plan.Stages.Length == 1 && OverAnOperand.Contains(plan.Terminal.Kind)
            ? null
            : Enumerable.Range(0, plan.Stages.Length)
                .Where(link => plan.Stages[link].OperandRoot == RootKind.Collection)
                .Select(link => (int?)link)
                .FirstOrDefault();
}
