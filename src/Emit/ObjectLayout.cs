using System;
using System.Linq;

namespace LinqLite.Emit;

// Up to three stages are one object, more are pairs of at most 48 bytes; an item wider than 8 bytes stands alone.
internal static class ObjectLayout
{
    public const int SingleLimit = 3;

    private const int PairSize = 2;

    public static ChainShape Of(ChainPlan plan, ObjectSpec spec)
    {
        var fold = new PlanFold(plan);
        var size = GroupSize(new ChainShape(plan, fold), spec.Stages);
        if (spec.Stages <= (size == PairSize ? SingleLimit : size))
        {
            return new ChainShape(plan, fold)
            {
                ClassName = spec.ClassName,
                Parameters = spec.Parameters,
                Implemented = spec.Implemented,
                Signatures = spec.Signatures,
                PerSite = spec.PerSite,
                StageCount = spec.Stages == plan.Stages.Length ? -1 : spec.Stages,
            };
        }

        var objects = new ChainShape[(spec.Stages + size - 1) / size];
        ChainShape? next = null;
        for (var level = objects.Length; level >= 1; level--)
        {
            var first = size * (level - 1);
            var end = Math.Min(first + size, spec.Stages);
            next = new ChainShape(plan, fold)
            {
                ClassName = level == 1 ? spec.ClassName : spec.ClassName + level,
                Parameters = spec.Parameters,
                Implemented = spec.Implemented ?? Outputs(plan, first, end),
                Signatures = spec.Signatures,
                PerSite = spec.PerSite,
                Level = level,
                FirstStage = first,
                StageCount = end,
                Next = next,
                Carriers = objects,
            };
            objects[level - 1] = next;
        }

        return objects[^1];
    }

    private static int GroupSize(ChainShape shape, int stages)
    {
        var held = Enumerable.Range(0, stages).Where(shape.Holds).ToList();
        return held.Count == 0 ? stages
            : held.Any(stage => IsWide(shape.Plan.Stages[stage])) ? 1
            : PairSize;
    }

    private static bool IsWide(Stage stage) =>
        stage.ArgumentKind == ArgumentKind.Item && !TypeText.FitsEightBytes(stage.ArgumentType);

    private static string[] Outputs(ChainPlan plan, int first, int end) => Enumerable.Range(first + 1, end - first)
        .Select(position => plan.Stages[position - 1].ResultElementType)
        .Concat(first == 0 && RootTraits.Generated(plan.Root) ? [plan.ElementType] : [])
        .DistinctBy(TypeText.RunTimeType)
        .ToArray();
}
