using System;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// Any sequence by its interface enumerator, which the foreach disposes on every way out.
internal sealed class EnumerableSource : ReadSource
{
    public override SourceKind Kind => SourceKind.Enumerable;

    public override Capabilities Capabilities =>
        new(CountCost.Unknown, AccessKind.Forward, ElementOrder.Source, LinqCount: LinqCount.None);

    public override CsType Type(SourceNode node) =>
        Cs.Generic("global::System.Collections.Generic.IEnumerable", TypeText.Parse(node.Element));

    public override CsExpression Length(CsExpression items) =>
        throw new InvalidOperationException("A sequence has no count ahead of its walk.");
}
