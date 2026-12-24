using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class PredicateTerminal
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit) =>
        shape.Plan.Terminal.Kind == TerminalKind.CountPredicate ? Counting(shape, exit) : Deciding(shape, exit);

    private static IEnumerable<CsStatement> Counting(ChainShape shape, TerminalExit exit)
    {
        var accumulator = Cs.Id(shape.Accumulator);
        yield return Cs.Local(TypeText.Parse(shape.Plan.Terminal.ResultType), shape.Accumulator, Cs.Literal(0));
        var body = new List<CsStatement>();
        var current = FusedLoop.Stages(shape, false, body);
        var add = NodeFactory.Checked(Cs.Binary(CsOperator.Add, accumulator, Cs.Literal(1)));
        body.Add(Cs.If(Test(shape, current), Cs.Body(Cs.Statement(Cs.Assign(accumulator, add)))));
        foreach (var statement in FusedLoop.Over(shape, body))
        {
            yield return statement;
        }

        foreach (var statement in exit.Answer(accumulator))
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Deciding(ChainShape shape, TerminalExit exit)
    {
        var any = shape.Plan.Terminal.Kind == TerminalKind.AnyPredicate;
        var body = new List<CsStatement>();
        var current = FusedLoop.Stages(shape, false, body);
        var test = Test(shape, current);
        var decided = any ? test : Cs.Unary(CsOperator.Not, test);
        body.Add(Cs.If(decided, Cs.Body([.. exit.Answer(Cs.Literal(any))])));
        foreach (var statement in FusedLoop.Over(shape, body))
        {
            yield return statement;
        }

        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    private static CsExpression Test(ChainShape shape, string current) =>
        Cs.Id(shape.Plan.Terminal.Arguments[0].Name).Call(Cs.Id(current));
}
