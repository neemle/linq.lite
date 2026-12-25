using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// LongCount, Sum, Average, Min, Max, MinBy, MaxBy and Contains with a comparer: the loop of the reference.
internal static class ReducingTerminal
{
    private const string Tally = "tally";

    private const string Candidate = "candidate";

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var parts = FirstElement.Taken(shape, Parts(shape, exit));
        return Defaulted(shape, exit) is { } direct
            ? Split(shape, parts, (direct.Test, FirstElement.Taken(shape, direct.Parts)))
            : parts.Fused(shape);
    }

    private static readonly Dictionary<TerminalKind, Func<ChainShape, TerminalExit, TerminalParts>> Loops = new()
    {
        { TerminalKind.LongCount, Counting },
        { TerminalKind.LongCountPredicate, Counting },
        { TerminalKind.SumNumber, SummingTerminal.Sum },
        { TerminalKind.SumSelector, SummingTerminal.Sum },
        { TerminalKind.Average, SummingTerminal.Average },
        { TerminalKind.AverageSelector, SummingTerminal.Average },
        { TerminalKind.MinNumber, NumberExtreme.Parts },
        { TerminalKind.MaxNumber, NumberExtreme.Parts },
        { TerminalKind.MinSelector, NumberExtreme.Parts },
        { TerminalKind.MaxSelector, NumberExtreme.Parts },
        { TerminalKind.MinElement, OrderedExtreme.OfValue },
        { TerminalKind.MaxElement, OrderedExtreme.OfValue },
        { TerminalKind.MinComparer, OrderedExtreme.OfValue },
        { TerminalKind.MaxComparer, OrderedExtreme.OfValue },
        { TerminalKind.MinProjected, OrderedExtreme.OfValue },
        { TerminalKind.MaxProjected, OrderedExtreme.OfValue },
        { TerminalKind.MinBy, OrderedExtreme.ByKey },
        { TerminalKind.MaxBy, OrderedExtreme.ByKey },
        { TerminalKind.MinByComparer, OrderedExtreme.ByKey },
        { TerminalKind.MaxByComparer, OrderedExtreme.ByKey },
        { TerminalKind.ContainsComparer, Containing },
    };

    public static TerminalParts Parts(ChainShape shape, TerminalExit exit) =>
        Loops[shape.Plan.Terminal.Kind](shape, exit);

    public static IEnumerable<CsStatement> Absent(ChainShape shape)
    {
        foreach (var argument in shape.CheckedArguments)
        {
            yield return ArgumentChecks.Rejected(argument.Name);
        }

        foreach (var statement in OverNothing(shape))
        {
            yield return statement;
        }
    }

    public static TerminalParts Over(
        ChainShape shape,
        CsStatement[] before,
        Func<CsExpression, CsStatement[]> use,
        CsStatement[] after) => new TerminalParts(before, Selected(shape, use), after);

    // The first loop takes an element and breaks; the second, over what is left, is entered only when it did.
    public static TerminalParts Opened(
        ChainShape shape,
        TerminalParts parts,
        Func<CsExpression, CsStatement[]> first,
        CsExpression held,
        Func<CsExpression, CsStatement[]> rest)
    {
        ElementPhase[] phases = [new(null, Selected(shape, first)), new(held, Selected(shape, rest))];
        return parts with { Phases = phases };
    }

    private static Func<string, CsStatement[]> Selected(ChainShape shape, Func<CsExpression, CsStatement[]> use)
    {
        var selects = TerminalForms.Argument(shape.Plan.Terminal.Kind) is TerminalArgumentForm.Selector
            or TerminalArgumentForm.Projection;
        return current => [Cs.Block([.. Read(shape, selects, current, use)])];
    }

    public static string ReadText(ChainShape shape) =>
        TerminalForms.Argument(shape.Plan.Terminal.Kind) is TerminalArgumentForm.Selector
            or TerminalArgumentForm.Projection
            ? Reductions.Accumulated(shape.Plan.Terminal)
            : shape.ElementText(shape.TerminalIndex);

    public static CsExpression Default() => NodeFactory.NullForgiving(NodeFactory.Default());

    public static CsStatement Set(CsExpression target, CsExpression value) =>
        Cs.Statement(Cs.Assign(target, value));

    private static IEnumerable<CsStatement> Read(
        ChainShape shape,
        bool selects,
        string current,
        Func<CsExpression, CsStatement[]> use)
    {
        if (!selects)
        {
            return use(Cs.Id(current));
        }

        var selector = Cs.Id(shape.Plan.Terminal.Arguments[0].Name);
        return [Cs.Var(Candidate, selector.Call(Cs.Id(current))), .. use(Cs.Id(Candidate))];
    }

    private static IEnumerable<CsStatement> OverNothing(ChainShape shape)
    {
        var loop = Loops[shape.Plan.Terminal.Kind];
        if (loop == Counting || loop == SummingTerminal.Sum)
        {
            return [Cs.Return(Cs.Literal(0))];
        }

        if (loop == Containing)
        {
            return [Cs.Return(Cs.Literal(false))];
        }

        if (loop == OrderedExtreme.OfValue || loop == OrderedExtreme.ByKey)
        {
            var text = loop == OrderedExtreme.ByKey ? shape.ElementText(shape.TerminalIndex) : ReadText(shape);
            return OrderedExtreme.OverNothing(shape, text);
        }

        return Reductions.Number(ReadText(shape)).Nullable ? [Cs.Return(Default())] : [Failures.Missing(shape)];
    }

    private static TerminalParts Counting(ChainShape shape, TerminalExit exit)
    {
        var tally = Cs.Id(Tally);
        var add = Set(tally, NodeFactory.Checked(Cs.Binary(CsOperator.Add, tally, Cs.Literal(1))));
        var predicate = shape.Plan.Terminal.Kind == TerminalKind.LongCountPredicate;
        return new TerminalParts(
            [Cs.Local(Cs.Type("long"), Tally, Cs.Literal(0))],
            current => predicate
                ? [Cs.If(Cs.Id(shape.Plan.Terminal.Arguments[0].Name).Call(Cs.Id(current)), Cs.Body(add))]
                : [add],
            [.. exit.Answer(tally)]);
    }

    private static TerminalParts Containing(ChainShape shape, TerminalExit exit)
    {
        var value = shape.Plan.Terminal.Arguments[0];
        var comparer = Cs.Id(shape.Plan.Terminal.Arguments[1].Name);
        return Contained(exit, element =>
            NodeFactory.NullForgiving(comparer).Member("Equals").Call(element, Cs.Id(value.Name)));
    }

    private static TerminalParts Contained(TerminalExit exit, Func<CsExpression, CsExpression> equal) => new(
        [],
        current =>
        [
            Cs.If(
                equal(NodeFactory.NullForgiving(Cs.Id(current))),
                Cs.Body([.. exit.Answer(Cs.Literal(true))])),
        ],
        [.. exit.Missing]);

    private static (CsExpression Test, TerminalParts Parts)? Defaulted(ChainShape shape, TerminalExit exit)
    {
        if (shape.Plan.Terminal.Kind != TerminalKind.ContainsComparer)
        {
            return OrderedExtreme.Defaulted(shape, exit);
        }

        var value = shape.Plan.Terminal.Arguments[0];
        var comparer = Cs.Id(shape.Plan.Terminal.Arguments[1].Name);
        var none = Cs.Binary(CsOperator.Equal, comparer, Cs.Literal(null));
        return (none, Contained(exit, element => TerminalTest.Comparison(value, element, Cs.Id(value.Name))));
    }

    private static IEnumerable<CsStatement> Split(
        ChainShape shape,
        TerminalParts parts,
        (CsExpression Test, TerminalParts Parts) direct)
    {
        IEnumerable<CsStatement> Walk(TerminalParts walked) =>
            SegmentWalk.Over(shape, shape.Stages, false, walked.Element, walked.Straight);
        var chosen = Cs.If(direct.Test, Cs.Body([.. Walk(direct.Parts)]), Cs.Block([.. Walk(parts)]));
        return [.. parts.Before, chosen, .. parts.After];
    }
}
