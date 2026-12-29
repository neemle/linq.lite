using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class PredicateTerminal
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit) =>
        Parts(shape, exit).Fused(shape);

    public static TerminalParts Parts(ChainShape shape, TerminalExit exit) =>
        shape.Plan.Terminal.Kind == TerminalKind.CountPredicate ? Counting(shape, exit) : Deciding(shape, exit);

    private static TerminalParts Counting(ChainShape shape, TerminalExit exit)
    {
        var accumulator = Cs.Id(shape.Accumulator);
        var add = NodeFactory.Checked(Cs.Binary(CsOperator.Add, accumulator, Cs.Literal(1)));
        return new TerminalParts(
            [Cs.Local(TypeText.Parse(shape.Plan.Terminal.ResultType), shape.Accumulator, Cs.Literal(0))],
            current => [Cs.If(Test(shape, current), Cs.Body(Cs.Statement(Cs.Assign(accumulator, add))))],
            [.. exit.Answer(accumulator)]);
    }

    private static TerminalParts Deciding(ChainShape shape, TerminalExit exit)
    {
        var any = shape.Plan.Terminal.Kind == TerminalKind.AnyPredicate;
        CsExpression Decided(CsExpression test) => any ? test : Cs.Unary(CsOperator.Not, test);
        return new TerminalParts(
            [],
            current => [Cs.If(Decided(Test(shape, current)), Cs.Body([.. exit.Answer(Cs.Literal(any))]))],
            [.. exit.Missing]);
    }

    private static CsExpression Test(ChainShape shape, string current) =>
        Cs.Id(shape.Plan.Terminal.Arguments[0].Name).Call(Cs.Id(current));
}
