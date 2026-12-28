using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class TerminalTest
{
    public static IEnumerable<CsStatement> Refused(ChainShape shape, string current) =>
        TerminalForms.Applied(shape.Plan.Terminal)
            .Select(argument => Accepts(shape, argument, Cs.Id(current)))
            .Select(accepted => Cs.If(Cs.Unary(CsOperator.Not, accepted), Cs.Body(Cs.Continue())));

    // The same tests around an element that is in no loop.
    public static CsStatement[] Guarded(ChainShape shape, string current, CsStatement[] accepted) =>
        TerminalForms.Applied(shape.Plan.Terminal).Reverse().Aggregate(
            accepted,
            (inner, argument) => [Cs.If(Accepts(shape, argument, Cs.Id(current)), Cs.Body(inner))]);

    public static CsExpression Comparison(TerminalArgument argument, CsExpression element, CsExpression value) =>
        NodeFactory.TypeReference(Cs.Generic("EqualityComparer", TypeText.Parse(argument.TypeText)))
            .Member("Default").Member("Equals").Call(element, value);

    private static CsExpression Accepts(ChainShape shape, TerminalArgument argument, CsExpression current) =>
        TerminalForms.Argument(shape.Plan.Terminal.Kind) == TerminalArgumentForm.Value
            ? Comparison(argument, current, Cs.Id(argument.Name))
            : Cs.Id(argument.Name).Call(current);
}
