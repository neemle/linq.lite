using System.Collections.Generic;

namespace LinqLite.Emit;

// One part of the sequence a chain answers about: the root, or the item or operand of an Append, Prepend or Concat.
internal readonly record struct Segment(int? Link)
{
    public static IReadOnlyList<Segment> Of(ChainPlan plan)
    {
        var segments = new List<Segment> { new(null) };
        for (var link = 0; link < plan.Stages.Length; link++)
        {
            var op = plan.Stages[link].Operator;
            if (op == OperatorKind.Prepend)
            {
                segments.Insert(0, new(link));
            }
            else if (op is OperatorKind.Append or OperatorKind.Concat)
            {
                segments.Add(new(link));
            }
        }

        return segments;
    }
}
