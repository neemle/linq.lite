using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Count, Any, First and ElementAt of a skip-take ask its source class: the source's own scan with another tail.
internal static class SkipTakeTerminal
{
    private const string Target = "target";
    private const string Found = "found";
    private const string Kept = "kept";

    private static readonly Dictionary<TerminalEmission, Func<ChainShape, IEnumerable<CsStatement>>> Answers = new()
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
        Func<ChainShape, IEnumerable<CsStatement>> looped) =>
        Answers.TryGetValue(shape.Emission!.Value, out var answer) ? answer(shape) : looped(shape);

    private static IEnumerable<CsStatement> Counted(ChainShape shape)
    {
        var math = NodeFactory.TypeReference(Cs.Type("global::System.Math"));
        var exit = TerminalExit.Of(shape) with
        {
            Answer = count =>
            {
                var past = Cs.Binary(CsOperator.Subtract, count, Lower(shape));
                var left = math.Member("Max").Call(past, Cs.Literal(0L));
                return [Cs.Return(NodeFactory.Cast(Cs.Type("int"), left))];
            },
        };
        var source = shape.Source();
        return source.State!.Kind == UnitKind.CollectionRoot && shape.Plan.Opening is not { Method: "OfType" }
            ? exit.Answer(CollectionLoop.Count(source))
            : AccumulatingTerminal.Statements(source, exit);
    }

    private static IEnumerable<CsStatement> First(ChainShape shape)
    {
        var exit = TerminalExit.Of(shape);
        if (shape.Plan.Terminal.Kind == TerminalKind.Any)
        {
            exit = exit with { Answer = _ => [Cs.Return(Cs.Literal(true))] };
        }

        var lower = Lower(shape);
        var reachable = Cs.Binary(CsOperator.LessThanOrEqual, lower, Cs.Literal(int.MaxValue));
        return Guarded(shape, reachable, lower, exit);
    }

    private static IEnumerable<CsStatement> At(ChainShape shape)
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
        return Guarded(shape, Cs.Binary(CsOperator.AndAlso, inside, reachable), at, TerminalExit.Of(shape));
    }

    private static IEnumerable<CsStatement> Guarded(
        ChainShape shape,
        CsExpression guard,
        CsExpression position,
        TerminalExit exit)
    {
        var target = Cs.Var(Target, NodeFactory.Cast(Cs.Type("int"), position));
        var scan = MapsAfterTheDispose(shape)
            ? KeptScan(shape, exit)
            : ElementAtTerminal.Scan(shape.Source(), Cs.Id(Target), exit.Answer);
        yield return Cs.If(guard, Cs.Body([target, .. scan]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    private static bool MapsAfterTheDispose(ChainShape shape) =>
        shape.IsIteratorSelect
        && shape.WalksCollection
        && (shape.Plan.Collection!.Walk == CollectionWalk.Interface
            || shape.Plan.Collection is { Walk: CollectionWalk.Enumerator, IsExact: false });

    private static IEnumerable<CsStatement> KeptScan(ChainShape shape, TerminalExit exit)
    {
        var source = shape.Source();
        var cut = shape.TrailingCut;
        yield return Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false));
        yield return Cs.Local(shape.Element(cut), Kept, NodeFactory.NullForgiving(NodeFactory.Default()));
        var scan = ElementAtTerminal.Scan(source, Cs.Id(Target), Keep, cut);
        foreach (var statement in scan)
        {
            yield return statement;
        }

        var after = new List<CsStatement>();
        var last = FusedLoop.Between(source, cut..shape.Stages, Kept, false, after);
        after.AddRange(exit.Answer(Cs.Id(last)));
        yield return Cs.If(Cs.Id(Found), Cs.Body([.. after]));
    }

    private static IEnumerable<CsStatement> Keep(CsExpression element) =>
    [
        Cs.Statement(Cs.Assign(Cs.Id(Kept), element)),
        Cs.Statement(Cs.Assign(Cs.Id(Found), Cs.Literal(true))),
        Cs.Break(),
    ];

    private static CsExpression Lower(ChainShape shape) => Cs.Id(shape.Groups[^1].Named(SkipTakeBounds.Lower));
}
