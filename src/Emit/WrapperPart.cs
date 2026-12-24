using System.Linq;

namespace LinqLite.Emit;

// The reference's outermost object over the links before End: a run of items, a run of operands, or another source.
internal readonly record struct WrapperPart(ArgumentKind Kind, int Start, int End)
{
    public bool IsWrapper => Kind is ArgumentKind.Item or ArgumentKind.Sequence;

    public bool HoldsItems => Kind == ArgumentKind.Item;

    public static WrapperPart Of(ChainPlan plan, int end)
    {
        var kind = end == 0 ? ArgumentKind.Delegate : plan.Stages[end - 1].ArgumentKind;
        var run = plan.Stages.Take(end).Reverse().TakeWhile(stage => stage.ArgumentKind == kind).Count();
        var part = new WrapperPart(kind, end - run, end);
        return part.IsWrapper ? part : new WrapperPart(ArgumentKind.Delegate, 0, end);
    }
}
