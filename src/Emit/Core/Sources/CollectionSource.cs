using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// A collection by its interface enumerator; its Count is what System.Linq sizes by.
internal sealed class CollectionSource : ReadSource
{
    public override SourceKind Kind => SourceKind.Collection;

    public override Capabilities Capabilities => new(CountCost.Free, AccessKind.Forward, ElementOrder.Source);

    public override CsType Type(SourceNode node) =>
        Cs.Generic("global::System.Collections.Generic.ICollection", TypeText.Parse(node.Element));

    public override CsExpression Length(CsExpression items) => items.Member("Count");
}
