using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// A list read by its indexer up to the count taken before the walk, as System.Linq counts behind a selector.
internal sealed class IndexedSource : SizedSource
{
    public override SourceKind Kind => SourceKind.ListLike;

    public override Capabilities Capabilities => new(CountCost.Free, AccessKind.Indexed, ElementOrder.Source);

    public override CsType Type(SourceNode node) =>
        Cs.Generic("global::System.Collections.Generic.List", TypeText.Parse(node.Element));
}
