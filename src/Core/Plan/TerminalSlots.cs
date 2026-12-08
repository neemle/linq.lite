// The query plan of docs/design-stage-composition.md, 3.1: what the front reads from a call chain, and what a programmatic front builds, before any BCL rule is applied.
namespace Neemle.LinqLite.Core.Plan;

/// <summary>The lambda arguments of a terminal in call order, each with the name of its parameter in the BCL (the argument check of a null delegate names it).</summary>
public static class TerminalSlots
{
    public static IReadOnlyList<(LambdaSlot Slot, string Name)> Of(Terminal terminal)
    {
        var slots = new List<(LambdaSlot, string)>();
        void Add(LambdaSlot? slot, string name)
        {
            if (slot != null) slots.Add((slot, name));
        }
        switch (terminal)
        {
            case CountT t: Add(t.Predicate, "predicate"); break;
            case AnyT t: Add(t.Predicate, "predicate"); break;
            case AllT t: Add(t.Predicate, "predicate"); break;
            case SingleT t: Add(t.Predicate, "predicate"); break;
            case FirstT t: Add(t.Predicate, "predicate"); break;
            case LastT t: Add(t.Predicate, "predicate"); break;
            case NumericT t: Add(t.Selector, "selector"); break;
            case ExtremeT t: Add(t.Selector, "selector"); break;
            case ExtremeByT t: Add(t.KeySelector, "keySelector"); break;
            case ToDictionaryT t:
                Add(t.KeySelector, "keySelector");
                Add(t.ElementSelector, "elementSelector");
                break;
            case AggregateT t:
                Add(t.Func, "func");
                Add(t.ResultSelector, "resultSelector");
                break;
        }
        return slots;
    }
}
