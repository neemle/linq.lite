using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// Up to three stages are one carrier, more are cut into one object per pair; a count belongs to the one before.
internal static class ObjectLayout
{
    public const int SingleLimit = 3;

    public static ChainShape Of(ChainPlan plan, ObjectSpec spec)
    {
        int[] held =
        [
            .. Enumerable.Range(0, spec.Stages)
                .Where(stage => plan.Stages[stage].ArgumentKind != ArgumentKind.Count),
        ];
        if (held.Length <= SingleLimit)
        {
            return new ChainShape(plan)
            {
                ClassName = spec.ClassName,
                Parameters = spec.Parameters,
                Implemented = spec.Implemented,
                Signatures = spec.Signatures,
                PerSite = spec.PerSite,
                Stepped = spec.Stepped,
                StageCount = spec.Stages == plan.Stages.Length ? -1 : spec.Stages,
            };
        }

        var objects = new List<ChainShape>();
        ChainShape? next = null;
        for (var level = (held.Length + 1) / 2; level >= 1; level--)
        {
            var first = level == 1 ? 0 : held[2 * (level - 1)];
            var end = next?.FirstStage ?? spec.Stages;
            next = new ChainShape(plan)
            {
                ClassName = level == 1 ? spec.ClassName : spec.ClassName + level,
                Parameters = spec.Parameters,
                Implemented = spec.Implemented ?? Outputs(plan, first, end),
                Signatures = spec.Signatures,
                PerSite = spec.PerSite,
                Stepped = spec.Stepped,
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

    private static string[] Outputs(ChainPlan plan, int first, int end) => Enumerable.Range(first + 1, end - first)
        .Select(position => plan.Stages[position - 1].ResultElementType)
        .DistinctBy(TypeText.RunTimeType)
        .ToArray();
}
