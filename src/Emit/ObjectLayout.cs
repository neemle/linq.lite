using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

internal sealed record ObjectSpec(
    string ClassName,
    IReadOnlyList<string> Parameters,
    IReadOnlyList<string>? Signatures,
    bool PerSite,
    int Stages,
    IReadOnlyList<string>? Implemented);

// Up to three stages are one carrier; more are split into pairs, one object of at most 48 bytes per pair of stages.
internal static class ObjectLayout
{
    public const int SingleLimit = 3;

    public static ChainShape Of(ChainPlan plan, ObjectSpec spec)
    {
        if (spec.Stages <= SingleLimit)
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
        for (var level = (spec.Stages + 1) / 2; level >= 1; level--)
        {
            var first = 2 * (level - 1);
            var end = Math.Min(first + 2, spec.Stages);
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

    private static string[] Outputs(ChainPlan plan, int first, int end) => Enumerable.Range(first + 1, end - first)
        .Select(position => plan.Stages[position - 1].ResultElementType)
        .DistinctBy(TypeText.RunTimeType)
        .ToArray();
}
