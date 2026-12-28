using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class AtEndTerminal
{
    private const string Length = "length";

    public static IEnumerable<CsStatement> Front(ChainShape shape, TerminalExit exit)
    {
        var length = Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember);
        yield return Read(shape, length, Cs.Literal(0), exit.Answer);
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    public static IEnumerable<CsStatement> Closed(ChainShape shape, TerminalExit exit)
    {
        var length = Cs.Id(Length);
        var held = Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember);
        if (ReadsUnchecked(shape))
        {
            var end = Arithmetic.Difference(held, Cs.Literal(1));
            foreach (var statement in Answered(shape, end, exit.Answer))
            {
                yield return statement;
            }

            yield break;
        }

        yield return NodeFactory.Int(Length, held);
        var last = Arithmetic.Difference(length, Cs.Literal(1));
        yield return Read(shape, length, last, exit.Answer);
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    // No test of the length where the call has refused the empty array: a part cut from a wrapper has not.
    private static bool ReadsUnchecked(ChainShape shape) =>
        shape.Emission is TerminalEmission.LastAtEnd or TerminalEmission.LastOrDefaultAtEnd
        && shape.Plan.Stages.Length > 0 && shape.RefusesEmptyArray;

    private static CsStatement Read(
        ChainShape shape,
        CsExpression length,
        CsExpression position,
        Func<CsExpression, IEnumerable<CsStatement>> answer)
    {
        var held = shape.Plan.Stages.Length == 0 ? CsOperator.GreaterThan : CsOperator.NotEqual;
        return Cs.If(Cs.Binary(held, length, Cs.Literal(0)), Cs.Body(Answered(shape, position, answer)));
    }

    private static CsStatement[] Answered(
        ChainShape shape,
        CsExpression position,
        Func<CsExpression, IEnumerable<CsStatement>> answer)
    {
        var item = NodeFactory.Index(Cs.Id(ChainShape.ItemsName), position);
        var body = new List<CsStatement>();
        var value = FusedLoop.Between(shape, 0..shape.Stages, FusedLoop.Item, false, body);
        body.AddRange(answer(Cs.Id(value)));
        var read = Cs.Local(shape.Element(0), FusedLoop.Item, item);
        return ReadOnce.Into(read, body);
    }
}
