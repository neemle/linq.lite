using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class ExtremeTerminal
{
    private const string Found = "found";

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var kind = shape.Plan.Terminal.Kind;
        var extreme = Cs.Id(shape.Accumulator);
        var found = Cs.Id(Found);
        yield return Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false));
        yield return Cs.Local(Cs.Type("int"), shape.Accumulator, Cs.Literal(0));
        var body = new List<CsStatement>();
        var current = Cs.Id(FusedLoop.Stages(shape, false, body));
        var replaces = Cs.Binary(
            CsOperator.OrElse,
            Cs.Unary(CsOperator.Not, found),
            Cs.Binary(TerminalForms.Replacing(kind), current, extreme));
        body.Add(
            Cs.If(
                replaces,
                Cs.Body(
                    Cs.Statement(Cs.Assign(extreme, current)),
                    Cs.Statement(Cs.Assign(found, Cs.Literal(true))))));
        foreach (var statement in FusedLoop.Over(shape, body))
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
