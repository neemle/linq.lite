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
    private const string Found = "found";
    private const string Kept = "kept";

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
        shape.SkipsAWrapper ? SkippedWrapper.Statements(shape, exit, looped)
        : Answers.TryGetValue(shape.Emission!.Value, out var answer) ? answer(shape, exit) : looped(shape, exit);

    public static bool Nests(ChainShape shape) => OverSequence(shape)
        && shape.Emission != TerminalEmission.SkipTakeCount
        && Answers.ContainsKey(shape.Emission!.Value)
        && Sums(shape.Plan, shape.Groups[^1].Links);

    public static bool MayNest(ChainShape shape) => Positioned.Contains(shape.Plan.Terminal.Kind)
        && PartitionGroup.Of(shape.Plan) is { Count: > 0 } groups
        && Sums(shape.Plan, groups[^1].Links)
        && (shape.Upstream is not null || shape.Plan.Stages.Any(stage => OperatorTraits.Indexed(stage.Operator))
            || Nests(shape));

    private static bool Sums(ChainPlan plan, IReadOnlyList<int> links) =>
        links.Count(link => plan.Stages[link].Operator == OperatorKind.Skip)
            + TerminalForms.Applied(plan.Terminal).Count()
            > SummedInOneNesting;

    private static bool OverSequence(ChainShape shape) => shape.State?.SkipTake?.Source?.Kind switch
    {
        UnitKind.ArrayOpaqueSequence or UnitKind.ListOpaqueSequence or UnitKind.OpaqueSequence => true,
        UnitKind.CollectionRoot => shape.Plan.Opening is null,
        _ => false,
    };

    private static IEnumerable<CsStatement> Counted(ChainShape shape, TerminalExit exit)
    {
        var math = NodeFactory.TypeReference(Cs.Type("global::System.Math"));
        var skipped = exit with
        {
            Answer = count =>
            {
                var past = Arithmetic.Difference(count, Lower(shape));
                var left = math.Member("Max").Call(past, Cs.Literal(0L));
                return exit.Answer(Arithmetic.Narrowed(left));
            },
        };
        var source = shape.Source().Counted();
        return source.State?.Kind == UnitKind.CollectionRoot && shape.Plan.Opening is not { Method: "OfType" }
            ? skipped.Answer(CollectionLoop.Count(source))
            : AccumulatingTerminal.Statements(source, skipped);
    }

    private static IEnumerable<CsStatement> First(ChainShape shape, TerminalExit exit)
    {
        var found = shape.Plan.Terminal.Kind == TerminalKind.Any
            ? exit with { Answer = _ => exit.Answer(Cs.Literal(true)) }
            : exit;
        var lower = Lower(shape);
        var reachable = Reachable(shape, lower);
        if (CountState.DeclaresUpper(shape, shape.Groups[^1]))
        {
            var held = Cs.Binary(CsOperator.LessThanOrEqual, lower, Upper(shape));
            reachable = reachable is null ? held : Cs.Binary(CsOperator.AndAlso, held, reachable);
        }

        var walk = Guarded(shape, reachable, lower, found);
        return shape.SizeOptimised.WalksFar ? walk.Prepend(Walked(lower)) : walk;
    }

    // With the switch on a far place is brought back into reach: no source has int.MaxValue elements past a filter.
    private static CsStatement Walked(CsExpression lower)
    {
        var last = Cs.Literal(int.MaxValue);
        var far = Cs.Binary(CsOperator.GreaterThan, lower, last);
        return Cs.If(
            Cs.Binary(CsOperator.AndAlso, StandDown.On, far),
            Cs.Body(Cs.Statement(Cs.Assign(lower, last))));
    }

    private static IEnumerable<CsStatement> At(ChainShape shape, TerminalExit exit)
    {
        var index = Cs.Id(ElementAtTerminal.IndexName(shape));
        var lower = Lower(shape);
        var at = Arithmetic.Sum(lower, index);
        var width = Arithmetic.Difference(Upper(shape), lower);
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
        var within = OverSequence(shape) ? Arithmetic.Difference(at, Cs.Id(SkipTakeBounds.Near)) : at;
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
        var name = Named(shape, Target);
        var type = OverSequence(shape) ? "uint" : "int";
        var target = Cs.Local(Cs.Type(type), name, Arithmetic.Converted(type, position));
        var found = MapsAfterTheDispose(shape)
            ? KeptScan(shape, exit)
            : ElementAtTerminal.Scan(shape.Source().Aimed(name), Cs.Id(name), exit.Answer);
        CsStatement[] scan = [target, .. found];
        CsStatement[] guarded = guard is null ? scan : [Cs.If(guard, Cs.Body(scan))];
        foreach (var statement in guarded.Concat(exit.Missing))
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
        var source = shape.Source().Aimed(Named(shape, Target));
        var cut = shape.TrailingCut;
        var (found, kept) = (Named(shape, Found), Named(shape, Kept));
        yield return Cs.Local(Cs.Type("bool"), found, Cs.Literal(false));
        yield return Cs.Local(shape.Element(cut), kept, NodeFactory.NullForgiving(NodeFactory.Default()));
        var scan = ElementAtTerminal.Scan(source, Cs.Id(Named(shape, Target)), value => Keep(found, kept, value), cut);
        foreach (var statement in scan)
        {
            yield return statement;
        }

        var after = new List<CsStatement>();
        var last = FusedLoop.Between(source, cut..shape.Stages, kept, false, after);
        after.AddRange(exit.Answer(Cs.Id(last)));
        yield return Cs.If(Cs.Id(found), Cs.Body([.. after]));
    }

    private static IEnumerable<CsStatement> Keep(string found, string kept, CsExpression element) =>
    [
        Cs.Statement(Cs.Assign(Cs.Id(kept), element)),
        Cs.Statement(Cs.Assign(Cs.Id(found), Cs.Literal(true))),
        Cs.Break(),
    ];

    private static CsExpression Lower(ChainShape shape) => Cs.Id(Named(shape, SkipTakeBounds.Lower));

    private static CsExpression Upper(ChainShape shape) => Cs.Id(Named(shape, SkipTakeBounds.Upper));

    private static string Named(ChainShape shape, string stem) => shape.Groups[^1].Named(stem);
}
