using System.Collections.Generic;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// Writes the kernel, asking the driver for loops; reads no stage or source. Empty answers over a handed-on empty array.
internal interface ISink
{
    TerminalKind Kind { get; }

    IEnumerable<CsStatement> Write(SinkNode node, ILoopDriver driver);

    CsStatement Empty(SinkNode node, CsType element);

    IEnumerable<CsTypeDeclaration> Helpers(ILoopDriver driver);
}
