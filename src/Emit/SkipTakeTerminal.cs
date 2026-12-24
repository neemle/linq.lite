using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Count, Any, First and ElementAt of a skip-take ask its source class: the source's own scan with another tail.
internal static class SkipTakeTerminal
{
    private const string Target = "target";

    private const int SummedInOneNesting = 2;

    private static readonly HashSet<TerminalKind> Positioned =
    [
        TerminalKind.Any, TerminalKind.First, TerminalKind.FirstOrDefault, TerminalKind.ElementAt,
        TerminalKind.ElementAtOrDefault,
    ];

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

    public static bool Nests(ChainShape shape) => OverSequence(shape)
        && shape.Emission != TerminalEmission.SkipTakeCount
        && Answers.ContainsKey(shape.Emission!.Value)
        && Sums(shape.Plan, shape.Groups[^1].Links);

    // Whether a body of the chain may nest: its nearest bound is read from the counts, link by link.
    public static bool MayNest(ChainShape shape) => Positioned.Contains(shape.Plan.Terminal.Kind)
        && (shape.Upstream is not null || shape.Plan.Stages.Any(stage => OperatorTraits.Indexed(stage.Operator)))
        && PartitionGroup.Of(shape.Plan) is { Count: > 0 } groups
        && Sums(shape.Plan, groups[^1].Links);

    private static bool Sums(ChainPlan plan, IReadOnlyList<int> links) =>
        links.Count(link => plan.Stages[link].Operator == OperatorKind.Skip) + plan.Terminal.Arguments.Length
            > SummedInOneNesting;

    private static bool OverSequence(ChainShape shape) =>
        shape.State?.SkipTake?.Source?.Kind is UnitKind.ArrayOpaqueSequence or UnitKind.ListOpaqueSequence;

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
        return Guarded(shape, Reachable(shape, lower), lower, found);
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
        var guard = Reachable(shape, at) is { } reachable
            ? Cs.Binary(CsOperator.AndAlso, inside, reachable)
            : inside;
        return Guarded(shape, guard, at, exit);
    }

    private static CsExpression? Reachable(ChainShape shape, CsExpression at)
    {
        var within = OverSequence(shape) ? Cs.Binary(CsOperator.Subtract, at, Cs.Id(SkipTakeBounds.Near)) : at;
        return OverSequence(shape) && !Nests(shape)
            ? null
            : Cs.Binary(CsOperator.LessThanOrEqual, within, Cs.Literal(int.MaxValue));
    }

    private static IEnumerable<CsStatement> Guarded(
        ChainShape shape,
        CsExpression? guard,
        CsExpression position,
        TerminalExit exit)
    {
        var target = Cs.Var(Target, NodeFactory.Cast(Cs.Type(OverSequence(shape) ? "uint" : "int"), position));
        CsStatement[] scan = [target, .. ElementAtTerminal.Scan(shape.Source(), Cs.Id(Target), exit.Answer)];
        CsStatement[] guarded = guard is null ? scan : [Cs.If(guard, Cs.Body(scan))];
        foreach (var statement in guarded.Concat(exit.Missing))
        {
            yield return statement;
        }
    }

    private static CsExpression Lower(ChainShape shape) => Cs.Id(shape.Groups[^1].Named(SkipTakeBounds.Lower));
}
