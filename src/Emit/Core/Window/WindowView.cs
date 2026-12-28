using System.Linq;

namespace LinqLite.Emit.Core;

// How a windowed list is handed to the loop: by position up to a count taken first, or live, as MoveNext reads it.
internal static class WindowView
{
    public static SourceKind Of(PlanSegment segment, WalkForm walk) =>
        !segment.FromEnd
        && (walk is WalkForm.LiveIndex or WalkForm.Enumerator
            || segment.Stages.Any(node => !CoreWindows.Open(node.Operator)))
            ? SourceKind.List
            : SourceKind.ListLike;
}
