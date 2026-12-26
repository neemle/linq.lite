using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit.Core;

// The count links a loop takes as its bounds: those with only Select in front, so positions are still the source's.
internal static class CoreWindows
{
    public static bool Folds(OperatorKind kind) => kind is OperatorKind.Skip or OperatorKind.Take;

    public static bool Cuts(OperatorKind kind) => kind == OperatorKind.Take;

    public static bool Open(OperatorKind kind) => Folds(kind) || OperatorTraits.Elidable(kind);

    public static bool Takes(IReadOnlyList<ArgumentKind> arguments) =>
        arguments.Count == 1 && arguments[0] == ArgumentKind.Count;

    public static int[] Folded(IEnumerable<Stage> stages) =>
    [
        .. stages
            .Select((stage, link) => (stage.Operator, Link: link))
            .TakeWhile(one => Open(one.Operator))
            .Where(one => Folds(one.Operator))
            .Select(one => one.Link),
    ];
}
