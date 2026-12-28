using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// Around the loops of a segment: stage state nested by link, the stop flag, the guard and its label.
internal static class LoopFrames
{
    public static CsStatement Around(LoopBody body, IReadOnlyList<CsStatement> loops)
    {
        IReadOnlyList<CsStatement> inner = [.. loops, .. body.States.SelectMany(state => state.Finished)];
        foreach (var state in body.States)
        {
            inner = [.. state.Declared, .. Released(state, inner)];
        }

        if (body.Stops)
        {
            var flag = Cs.Id(LoopBody.Stopped);
            var declared = Cs.Local(Cs.Int, LoopBody.Stopped, Cs.Literal(-1));
            inner = [declared, .. inner, Cs.Statement(Cs.Assign(Cs.Id("_"), flag))];
        }

        return inner.Count == 1 ? inner[0] : Cs.Block([.. inner]);
    }

    public static IReadOnlyList<CsStatement> Labeled(LoopBody body, CsStatement loop) => body.Stops
        ? [loop, new CsStatement(StatementKind.Label, null!, body.Label) { Body = Cs.Body(Cs.Block([])) }]
        : [loop];

    public static IReadOnlyList<CsStatement> Guarded(bool stops, int link, IReadOnlyList<CsStatement> round) => stops
        ? [Cs.If(Cs.Binary(CsOperator.LessThanOrEqual, Cs.Id(LoopBody.Stopped), Cs.Literal(link)), Cs.Body([.. round]))]
        : round;

    private static IReadOnlyList<CsStatement> Released(LoopState state, IReadOnlyList<CsStatement> inner) =>
        state.Released.Count == 0
            ? inner
            : [Cs.Try(Cs.Body([.. inner]), null, Cs.Body([.. state.Released]))];
}
