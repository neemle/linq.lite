using System.Collections.Generic;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class ToArrayTerminal
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape) =>
        BufferedCollection.Needed(shape) ? BufferedCollection.Statements(shape) : SizedToArray.Statements(shape);
}
