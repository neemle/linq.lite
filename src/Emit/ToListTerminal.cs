using System.Collections.Generic;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class ToListTerminal
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit) =>
        BufferedCollection.Needed(shape)
            ? BufferedCollection.Statements(shape, exit)
            : SizedToList.Statements(shape, exit);
}
