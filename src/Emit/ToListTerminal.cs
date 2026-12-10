using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class ToListTerminal
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape) =>
        shape.Plan.Stages.Any(stage => stage.Operator == OperatorKind.Where)
            ? BufferedToList.Statements(shape)
            : SizedToList.Statements(shape);
}
