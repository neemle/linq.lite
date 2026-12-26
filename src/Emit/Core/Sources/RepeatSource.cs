using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// Enumerable.Repeat without its iterator: the items are the element. Indexed: System.Linq sizes its Select ahead.
internal sealed class RepeatSource : SizedSource
{
    public override SourceKind Kind => SourceKind.Repeat;

    public override Capabilities Capabilities => new(CountCost.Free, AccessKind.Indexed, ElementOrder.Source);

    public override CsType Type(SourceNode node) => TypeText.Parse(node.Element);

    protected override CsExpression Read(CsExpression items, CsExpression index) => items;
}
