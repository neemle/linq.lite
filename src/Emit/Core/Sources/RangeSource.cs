using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// Enumerable.Range without its iterator: the items are its start; the frame's check keeps every sum in range.
internal sealed class RangeSource : SizedSource
{
    public override SourceKind Kind => SourceKind.Range;

    public override Capabilities Capabilities => new(CountCost.Free, AccessKind.Indexed, ElementOrder.Source);

    public override CsType Type(SourceNode node) => Cs.Int;

    protected override CsExpression Read(CsExpression items, CsExpression index) =>
        Cs.Binary(CsOperator.Add, items, index);
}
