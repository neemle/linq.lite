using System.Linq;

namespace LinqLite.Emit;

// The reference's outermost object over the links before End: a run of items, a run of operands, or lambda links.
internal readonly record struct WrapperPart(ArgumentKind Kind, int Start, int End)
{
    public bool IsWrapper => Wraps(Kind);

    public bool HoldsItems => Kind == ArgumentKind.Item;

    public static WrapperPart Of(ChainPlan plan, int end)
    {
        var kind = end == 0 ? ArgumentKind.Delegate : plan.Stages[end - 1].ArgumentKind;
        var run = plan.Stages.Take(end).Reverse()
            .TakeWhile(stage => Wraps(kind) ? stage.ArgumentKind == kind : !Wraps(stage.ArgumentKind))
            .Count();
        return new WrapperPart(Wraps(kind) ? kind : ArgumentKind.Delegate, end - run, end);
    }

    private static bool Wraps(ArgumentKind kind) => kind is ArgumentKind.Item or ArgumentKind.Sequence;
}
