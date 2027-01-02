using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The try form of a terminal: its scan answers what it finds through Answer and falls through into Missing.
internal sealed record TerminalExit(
    Func<CsExpression, IEnumerable<CsStatement>> Answer,
    IReadOnlyList<CsStatement> Missing,
    IReadOnlyList<CsStatement> Second)
{
    public static TerminalExit Of(ChainShape shape) => TerminalForms.Only(shape.Plan.Terminal.Kind)
        ? Closed(shape) with { Second = [Failures.Second(shape)] }
        : shape.HandsBackMissing ? Closed(shape) with { Missing = ThrownByTheCaller.Miss(shape) }
        : Closed(shape);

    private static TerminalExit Closed(ChainShape shape) => new(value => [Cs.Return(value)], MissingAnswer(shape), []);

    public static CsExpression Defaulted(ChainShape shape) => TerminalForms.Fallback(shape.Plan.Terminal) is { } given
        ? Cs.Id(given.Name)
        : NodeFactory.NullForgiving(NodeFactory.Default());

    public static IReadOnlyList<CsStatement> MissingAnswer(ChainShape shape)
    {
        var kind = shape.Plan.Terminal.Kind;
        return TerminalForms.Result(kind) switch
        {
            ResultForm.Element => [Failures.IsIndexed(kind) ? Failures.Outside() : Failures.Missing(shape)],
            ResultForm.ElementOrDefault => [TerminalForms.Fallback(shape.Plan.Terminal) is null
                ? Nothing.Answered(shape.Plan.Terminal)
                : Cs.Return(Defaulted(shape))],
            ResultForm.Bool => [Cs.Return(Cs.Literal(kind == TerminalKind.AllPredicate))],
            _ => TerminalForms.Raises(kind) ? [Failures.Missing(shape)] : [],
        };
    }
}
