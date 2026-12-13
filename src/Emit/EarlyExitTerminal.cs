using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class EarlyExitTerminal
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape)
    {
        var kind = shape.Plan.Terminal.Kind;
        var body = new List<CsStatement>();
        var current = FusedLoop.Stages(shape, kind == TerminalKind.Any, body);
        body.Add(Cs.Return(kind == TerminalKind.Any ? Cs.Literal(true) : Cs.Id(current)));
        yield return FusedLoop.Over(shape, body);
        yield return After(shape);
    }

    private static CsStatement After(ChainShape shape) => shape.Plan.Terminal.Kind switch
    {
        TerminalKind.Any => Cs.Return(Cs.Literal(false)),
        TerminalKind.FirstOrDefault => Cs.Return(NodeFactory.NullForgiving(NodeFactory.Default())),
        _ => NoElements.Raise(shape),
    };
}
