using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A position in a grid behind Cast is read by its index: the reference boxes that cell alone and maps only it.
internal static class GridPosition
{
    private const string Cells = "cells";
    private const string At = "at";
    private const string Value = "value";

    private static readonly HashSet<TerminalKind> Positions =
    [
        TerminalKind.First,
        TerminalKind.FirstOrDefault,
        TerminalKind.Last,
        TerminalKind.LastOrDefault,
        TerminalKind.ElementAt,
        TerminalKind.ElementAtOrDefault,
    ];

    public static bool Applies(ChainShape shape) => Positions.Contains(shape.Plan.Terminal.Kind)
        && shape.Upstream is null && !shape.Compact && !shape.Stepped
        && shape.Plan.Opening is { Method: "Cast" }
        && shape.RangeLinks.Count == 0
        && shape.Plan.Stages.All(stage =>
            stage.Operator is OperatorKind.Select or OperatorKind.Skip or OperatorKind.Take)
        && (!shape.HasCounts || shape.AsWritten)
        && shape.SkipTakeGroups.Count() <= 1
        && shape.SkipTakeGroups.All(group => shape.Places(group).Count == 1);

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var cells = Cs.Id(Cells);
        var at = Cs.Id(At);
        var length = cells.Member("Length");
        var group = shape.SkipTakeGroups.SingleOrDefault();
        CsExpression lower = group is null ? Cs.Literal(0L) : Cs.Id(group.Named(SkipTakeBounds.Lower));
        CsExpression upper = group is null ? Cs.Literal(long.MaxValue) : Cs.Id(group.Named(SkipTakeBounds.Upper));
        var index = shape.Plan.Terminal.Kind is TerminalKind.ElementAt or TerminalKind.ElementAtOrDefault
            ? Cs.Id(ElementAtTerminal.IndexName(shape))
            : null;
        var fromEnd = shape.Plan.Terminal.Kind is TerminalKind.Last or TerminalKind.LastOrDefault;
        var math = NodeFactory.TypeReference(Cs.Type("global::System.Math"));
        var position = fromEnd ? math.Member("Min").Call(upper, Arithmetic.Difference(length, Cs.Literal(1L)))
            : index is null ? lower
            : Arithmetic.Sum(lower, index);
        CsExpression inside = fromEnd
            ? Cs.Binary(CsOperator.GreaterThanOrEqual, at, lower)
            : Cs.Binary(
                CsOperator.AndAlso,
                Cs.Binary(CsOperator.LessThanOrEqual, at, upper),
                Cs.Binary(CsOperator.LessThan, at, length));
        if (index is not null)
        {
            var positive = Cs.Binary(CsOperator.GreaterThanOrEqual, index, Cs.Literal(0));
            inside = Cs.Binary(CsOperator.AndAlso, positive, inside);
        }

        yield return Cs.Var(Cells, GridLoop.Span(shape.Plan.Opening!));
        yield return Cs.Var(At, position);
        yield return Cs.If(inside, Cs.Body([.. Answered(shape, exit)]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    private static List<CsStatement> Answered(ChainShape shape, TerminalExit exit)
    {
        var cell = NodeFactory.Index(Cs.Id(Cells), Arithmetic.Narrowed(Cs.Id(At)));
        var body = new List<CsStatement>
        {
            Cs.Local(shape.Element(0), FusedLoop.Item, NodeFactory.NullForgiving(cell)),
        };
        var last = FullScanTerminal.Selected(shape, 0..shape.Stages, FusedLoop.Item, Value, body);
        body.AddRange(exit.Answer(Cs.Id(last)));
        return body;
    }
}
