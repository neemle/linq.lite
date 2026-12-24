using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Count, Any, First and ElementAt of a skip-take ask its source class: the source's own scan with another tail.
internal static class SkipTakeTerminal
{
    private const string Target = "target";

    private static readonly Dictionary<TerminalEmission, Func<ChainShape, IEnumerable<CsStatement>>> Answers = new()
    {
        { TerminalEmission.SkipTakeCount, Counted },
        { TerminalEmission.SkipTakeAny, First },
        { TerminalEmission.SkipTakeFirst, First },
        { TerminalEmission.SkipTakeFirstOrDefault, First },
        { TerminalEmission.SkipTakeElementAt, At },
        { TerminalEmission.SkipTakeElementAtOrDefault, At },
    };

    public static IEnumerable<CsStatement> Statements(
        ChainShape shape,
        Func<ChainShape, IEnumerable<CsStatement>> looped)
    {
        var folded = SkipTakeBounds.Fold(shape, shape.Stages, stage => Cs.Id(shape.Local(stage)));
        var answered = Answers.TryGetValue(shape.Emission!.Value, out var answer) ? answer(shape) : looped(shape);
        return DeadSkip.Choosing(shape, folded, answered, looped);
    }

    private static IEnumerable<CsStatement> Counted(ChainShape shape)
    {
        var math = NodeFactory.TypeReference(Cs.Type("global::System.Math"));
        var exit = TerminalExit.Of(shape) with
        {
            Answer = count =>
            {
                var past = Cs.Binary(CsOperator.Subtract, count, Cs.Id(SkipTakeBounds.Lower));
                var left = math.Member("Max").Call(past, Cs.Literal(0L));
                return [Cs.Return(NodeFactory.Cast(Cs.Type("int"), left))];
            },
        };
        return AccumulatingTerminal.Statements(shape.Unpartitioned(), exit);
    }

    private static IEnumerable<CsStatement> First(ChainShape shape)
    {
        var exit = TerminalExit.Of(shape);
        if (shape.Plan.Terminal.Kind == TerminalKind.Any)
        {
            exit = exit with { Answer = _ => [Cs.Return(Cs.Literal(true))] };
        }

        var lower = Cs.Id(SkipTakeBounds.Lower);
        var reachable = Cs.Binary(CsOperator.LessThanOrEqual, lower, Cs.Literal(int.MaxValue));
        return Guarded(shape, reachable, lower, exit);
    }

    private static IEnumerable<CsStatement> At(ChainShape shape)
    {
        var index = Cs.Id(ElementAtTerminal.IndexName(shape));
        var lower = Cs.Id(SkipTakeBounds.Lower);
        var at = Cs.Binary(CsOperator.Add, lower, index);
        var width = Cs.Binary(CsOperator.Subtract, Cs.Id(SkipTakeBounds.Upper), lower);
        var inside = Cs.Binary(
            CsOperator.AndAlso,
            Cs.Binary(CsOperator.GreaterThanOrEqual, index, Cs.Literal(0)),
            Cs.Binary(CsOperator.LessThanOrEqual, index, width));
        var reachable = Cs.Binary(CsOperator.LessThanOrEqual, at, Cs.Literal(int.MaxValue));
        return Guarded(shape, Cs.Binary(CsOperator.AndAlso, inside, reachable), at, TerminalExit.Of(shape));
    }

    private static IEnumerable<CsStatement> Guarded(
        ChainShape shape,
        CsExpression guard,
        CsExpression position,
        TerminalExit exit)
    {
        var target = Cs.Var(Target, NodeFactory.Cast(Cs.Type("int"), position));
        var scan = ElementAtTerminal.Scan(shape.Unpartitioned(), Cs.Id(Target), exit.Answer);
        yield return Cs.If(guard, Cs.Body([target, .. scan]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }
}
