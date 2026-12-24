using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Count, Any, First and ElementAt of a skip-take ask its source class: the source's own scan with another tail.
internal static class SkipTakeTerminal
{
    private const string Target = "target";

    private static readonly Dictionary<
        TerminalEmission,
        Func<ChainShape, TerminalExit, IEnumerable<CsStatement>>> Answers = new()
    {
        { TerminalEmission.SkipTakeCount, Counted },
        { TerminalEmission.SkipTakeAny, First },
        { TerminalEmission.SkipTakeFirst, First },
        { TerminalEmission.SkipTakeFirstOrDefault, First },
        { TerminalEmission.SkipTakeElementAt, At },
        { TerminalEmission.SkipTakeElementAtOrDefault, At },
        { TerminalEmission.IteratorSelectAny, First },
        { TerminalEmission.IteratorSelectFirst, First },
        { TerminalEmission.IteratorSelectFirstOrDefault, First },
        { TerminalEmission.IteratorSelectElementAt, At },
        { TerminalEmission.IteratorSelectElementAtOrDefault, At },
    };

    public static IEnumerable<CsStatement> Statements(
        ChainShape shape,
        TerminalExit exit,
        Func<ChainShape, TerminalExit, IEnumerable<CsStatement>> looped) =>
        Answers.TryGetValue(shape.Emission!.Value, out var answer) ? answer(shape, exit) : looped(shape, exit);

    private static IEnumerable<CsStatement> Counted(ChainShape shape, TerminalExit exit)
    {
        var math = NodeFactory.TypeReference(Cs.Type("global::System.Math"));
        var skipped = exit with
        {
            Answer = count =>
            {
                var past = Cs.Binary(CsOperator.Subtract, count, Lower(shape));
                var left = math.Member("Max").Call(past, Cs.Literal(0L));
                return exit.Answer(NodeFactory.Cast(Cs.Type("int"), left));
            },
        };
        return AccumulatingTerminal.Statements(shape.Source(), skipped);
    }

    private static IEnumerable<CsStatement> First(ChainShape shape, TerminalExit exit)
    {
        var found = shape.Plan.Terminal.Kind == TerminalKind.Any
            ? exit with { Answer = _ => exit.Answer(Cs.Literal(true)) }
            : exit;
        var lower = Lower(shape);
        var reachable = Cs.Binary(CsOperator.LessThanOrEqual, lower, Cs.Literal(int.MaxValue));
        return Guarded(shape, reachable, lower, found);
    }

    private static IEnumerable<CsStatement> At(ChainShape shape, TerminalExit exit)
    {
        var index = Cs.Id(ElementAtTerminal.IndexName(shape));
        var lower = Lower(shape);
        var at = Cs.Binary(CsOperator.Add, lower, index);
        var upper = Cs.Id(shape.Groups[^1].Named(SkipTakeBounds.Upper));
        var width = Cs.Binary(CsOperator.Subtract, upper, lower);
        var inside = Cs.Binary(
            CsOperator.AndAlso,
            Cs.Binary(CsOperator.GreaterThanOrEqual, index, Cs.Literal(0)),
            Cs.Binary(CsOperator.LessThanOrEqual, index, width));
        var reachable = Cs.Binary(CsOperator.LessThanOrEqual, at, Cs.Literal(int.MaxValue));
        return Guarded(shape, Cs.Binary(CsOperator.AndAlso, inside, reachable), at, exit);
    }

    private static IEnumerable<CsStatement> Guarded(
        ChainShape shape,
        CsExpression guard,
        CsExpression position,
        TerminalExit exit)
    {
        var target = Cs.Var(Target, NodeFactory.Cast(Cs.Type("int"), position));
        var scan = ElementAtTerminal.Scan(shape.Source(), Cs.Id(Target), exit.Answer);
        yield return Cs.If(guard, Cs.Body([target, .. scan]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    private static CsExpression Lower(ChainShape shape) => Cs.Id(shape.Groups[^1].Named(SkipTakeBounds.Lower));
}
