using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The chain as System.Linq writes it, for a window with nothing in it, where no lambda of the chain would run.
internal static class WindowHandback
{
    public static CsExpression Of(PlanSegment segment) => segment.Stages.Aggregate(
        Root(segment.Source.Kind),
        (chain, node) => ForeignList.Linq(OperatorTraits.Method(node.Operator))
            .Call([chain, .. node.Arguments.Select((_, at) => Cs.Id(node.LocalOf(at)))]));

    private static CsExpression Root(SourceKind kind)
    {
        var items = Cs.Id(CoreNames.Items);
        return kind switch
        {
            SourceKind.Range => ForeignList.Linq(nameof(SourceKind.Range)).Call(items, Cs.Id(SizedSource.Size)),
            SourceKind.Repeat => ForeignList.Linq(nameof(SourceKind.Repeat)).Call(items, Cs.Id(SizedSource.Size)),
            _ => items,
        };
    }
}
