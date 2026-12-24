using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class FoldTerminal
{
    private const string Found = "found";

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit) =>
        TerminalForms.Raises(shape.Plan.Terminal.Kind) ? Unseeded(shape, exit) : Seeded(shape, exit);

    public static IEnumerable<CsStatement> Absent(ChainShape shape)
    {
        foreach (var argument in shape.CheckedArguments)
        {
            yield return Cs.If(
                Cs.Binary(CsOperator.Equal, Cs.Id(argument.Name), Cs.Literal(null)),
                Cs.Body(ArgumentChecks.Throw(argument.Name)));
        }

        yield return TerminalForms.Raises(shape.Plan.Terminal.Kind)
            ? Failures.Missing(shape)
            : Cs.Return(Finished(shape, Cs.Id(shape.Plan.Terminal.Arguments[0].Name)));
    }

    public static TerminalParts Parts(ChainShape shape)
    {
        var seed = shape.Plan.Terminal.Arguments[0];
        var func = shape.Plan.Terminal.Arguments[1];
        var accumulator = Cs.Id(shape.Accumulator);
        return new TerminalParts(
            [Cs.Local(TypeText.Parse(seed.TypeText), shape.Accumulator, Cs.Id(seed.Name))],
            current => Folded(func, accumulator, current),
            Cs.Return(Finished(shape, accumulator)));
    }

    private static IEnumerable<CsStatement> Seeded(ChainShape shape, TerminalExit exit)
    {
        var accumulator = Cs.Id(shape.Accumulator);
        var parts = Parts(shape);
        foreach (var statement in parts.Before)
        {
            yield return statement;
        }

        foreach (var statement in SegmentWalk.Over(
            shape, shape.Stages, false, current => [parts.Element(current)]))
        {
            yield return statement;
        }

        foreach (var statement in exit.Answer(shape.DefersSelector ? accumulator : Finished(shape, accumulator)))
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Unseeded(ChainShape shape, TerminalExit exit)
    {
        var accumulator = Cs.Id(shape.Accumulator);
        var found = Cs.Id(Found);
        var result = TypeText.Parse(shape.Plan.Terminal.ResultType);
        yield return Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false));
        yield return Cs.Local(result, shape.Accumulator, NodeFactory.NullForgiving(NodeFactory.Default()));
        var none = Cs.Unary(CsOperator.Not, found);
        CsStatement[] Seed(string current) =>
        [
            Cs.Statement(Cs.Assign(accumulator, NodeFactory.NullForgiving(Cs.Id(current)))),
            Cs.Statement(Cs.Assign(found, Cs.Literal(true))),
        ];
        CsStatement Next(string current) => Folded(shape.Plan.Terminal.Arguments[0], accumulator, current);
        foreach (var statement in SegmentWalk.Over(
            shape,
            shape.Stages,
            false,
            current => [Cs.If(none, Cs.Body([.. Seed(current), Cs.Continue()])), Next(current)],
            current => [Cs.If(none, Cs.Body(Seed(current)), Cs.Block([Next(current)]))]))
        {
            yield return statement;
        }

        yield return Cs.If(Cs.Unary(CsOperator.Not, found), Cs.Body([.. exit.Missing]));
        foreach (var statement in exit.Answer(accumulator))
        {
            yield return statement;
        }
    }

    private static CsStatement Folded(TerminalArgument func, CsExpression accumulator, string current)
    {
        var element = NodeFactory.NullForgiving(Cs.Id(current));
        return Cs.Statement(Cs.Assign(accumulator, Cs.Id(func.Name).Call(accumulator, element)));
    }

    private static CsExpression Finished(ChainShape shape, CsExpression accumulated) =>
        TerminalForms.Result(shape.Plan.Terminal.Kind) == ResultForm.Selected
            ? Cs.Id(shape.Plan.Terminal.Arguments[2].Name).Call(accumulated)
            : accumulated;
}
