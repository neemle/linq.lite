using System.Collections.Generic;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// Ends one loop and is the source of the next; Release gives the buffer back after that loop, also on a throw.
internal interface IBarrier
{
    OperatorKind Operator { get; }

    // The terminal whose walk of the root System.Linq's gathering makes: the frame asks the unit table for its view.
    TerminalKind Reads { get; }

    Capabilities After(Capabilities before);

    IEnumerable<CsStatement> Collect(BarrierNode node, ILoopDriver driver);

    IEnumerable<CsStatement> Release(BarrierNode node);
}
