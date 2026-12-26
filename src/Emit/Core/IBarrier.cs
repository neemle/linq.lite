using System.Collections.Generic;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// Ends one loop and feeds the next: Open, then a try of Collect and the rest, Release; Reads names its root walk.
internal interface IBarrier
{
    OperatorKind Operator { get; }

    EmptyAnswer OnEmptyArray { get; }

    TerminalKind Reads { get; }

    bool Takes(IReadOnlyList<ArgumentKind> arguments);

    string? Returns(string input, string output);

    Capabilities After(Capabilities before);

    IEnumerable<CsStatement> Open(BarrierNode node, ILoopDriver driver);

    IEnumerable<CsStatement> Collect(BarrierNode node, ILoopDriver driver);

    ISource Buffer(BarrierNode node);

    IEnumerable<CsStatement> Release(BarrierNode node);
}
