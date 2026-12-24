using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// Up to three stages are one object, more are pairs of at most 48 bytes; an item wider than 8 bytes stands alone.
internal static class ObjectLayout
{
    public const int SingleLimit = 3;

    private const int PairSize = 2;

    public static ChainShape Of(ChainPlan plan, ObjectSpec spec)
    {
        var size = GroupSize(plan, spec.Stages);
        if (spec.Stages <= (size == PairSize ? SingleLimit : size))
        {
            return new ChainShape(plan)
            {
                ClassName = spec.ClassName,
                Parameters = spec.Parameters,
                Implemented = spec.Implemented,
                Signatures = spec.Signatures,
                PerSite = spec.PerSite,
                StageCount = spec.Stages == plan.Stages.Length ? -1 : spec.Stages,
            };
        }

        var objects = new List<ChainShape>();
        ChainShape? next = null;
        for (var level = (spec.Stages + size - 1) / size; level >= 1; level--)
        {
            var first = size * (level - 1);
            var end = Math.Min(first + size, spec.Stages);
            next = new ChainShape(plan)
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
            objects.Insert(0, next);
        }

        return objects[^1];
    }

    private static int GroupSize(ChainPlan plan, int stages)
    {
        var shape = new ChainShape(plan);
        var held = Enumerable.Range(0, stages).Where(shape.Holds).ToList();
        return held.Count == 0 ? stages
            : held.Any(stage => IsWide(plan.Stages[stage])) ? 1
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
