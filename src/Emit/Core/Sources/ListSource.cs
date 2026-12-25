using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// A list walked by its own enumerator, which throws on a change; Forward, so that no sink reads past that check.
internal sealed class ListSource : ReadSource
{
    public override SourceKind Kind => SourceKind.List;

    public override Capabilities Capabilities => new(CountCost.Free, AccessKind.Forward, ElementOrder.Source);

    public override CsType Type(SourceNode node) =>
        Cs.Generic("global::System.Collections.Generic.List", TypeText.Parse(node.Element));

    public override CsExpression Length(CsExpression items) => items.Member("Count");
}
