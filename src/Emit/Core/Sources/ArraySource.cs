using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The foreach System.Linq writes over an array, without a bounds test; a list handed on as its span reads the same.
internal sealed class ArraySource : ReadSource
{
    public override SourceKind Kind => SourceKind.Array;

    public override Capabilities Capabilities => new(CountCost.Free, AccessKind.Indexed, ElementOrder.Source);

    public override CsType Type(SourceNode node) => TypeSpelling.ArrayOf(TypeText.Parse(node.Element));

    public override CsExpression Length(CsExpression items) => items.Member("Length");
}
