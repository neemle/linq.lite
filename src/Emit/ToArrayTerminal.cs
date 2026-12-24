using System.Collections.Generic;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class ToArrayTerminal
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit) =>
        BufferedCollection.Needed(shape)
            ? BufferedCollection.Statements(shape, exit)
            : shape.SizedByCells ? GridLoop.ToArray(shape, exit)
            : SizedToArray.Statements(shape, exit);
}
