using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// Min and Max raise over nothing in words that follow the sequence and the runtime, so System.Linq is asked over it.
internal interface IRaisingSink : ISink
{
    CsStatement Empty(SinkNode node, CsType element, CsExpression nothing);
}
