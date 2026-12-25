using System.Collections.Generic;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// Ends one loop and is the source of the next; Release gives the buffer back after that loop, also on a throw.
internal interface IBarrier
{
    OperatorKind Operator { get; }

    Capabilities After(Capabilities before);

    IEnumerable<CsStatement> Collect(BarrierNode node, ILoopDriver driver);

    IEnumerable<CsStatement> Release(BarrierNode node);
}
