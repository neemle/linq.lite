using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The seed is beaten or equalled by every int, so the first element always takes it and no loop tests the flag.
internal static class ExtremeTerminal
{
    private const string Found = "found";

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var kind = shape.Plan.Terminal.Kind;
        var extreme = Cs.Id(shape.Accumulator);
        var found = Cs.Id(Found);
        yield return Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false));
        var seed = NodeFactory.TypeReference(Cs.Type("global::System.Int32")).Member(TerminalForms.Seed(kind));
        yield return Cs.Local(Cs.Type("int"), shape.Accumulator, seed);
        foreach (var statement in SegmentWalk.Over(shape, shape.Stages, false, current =>
        {
            return
            [
                Cs.If(
                    Cs.Binary(TerminalForms.Replacing(kind), Cs.Id(current), extreme),
                    Cs.Body(
                        Cs.Statement(Cs.Assign(extreme, Cs.Id(current))),
                        Cs.Statement(Cs.Assign(found, Cs.Literal(true))))),
            ];
        }))
        {
            yield return statement;
        }

        yield return Cs.If(Cs.Unary(CsOperator.Not, found), Cs.Body([.. exit.Missing]));
        foreach (var statement in exit.Answer(extreme))
        {
            yield return statement;
        }
    }
}
