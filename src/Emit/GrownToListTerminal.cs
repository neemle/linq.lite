using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// One Add per element: a generic Select then added values is sized first, else the list grows as System.Linq's.
internal static class GrownToListTerminal
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var list = Cs.Id(shape.Accumulator);
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        yield return Cs.Local(type, shape.Accumulator, NodeFactory.New(type, Capacity(shape)));
        var walked = shape.Compact && shape.Wraps
            ? SegmentWalk.Over(
                shape, shape.Stages, false, item => [Cs.Statement(list.Member("Add").Call(Cs.Id(item)))])
            : Fused(shape, list);
        foreach (var statement in walked.Concat(exit.Answer(list)))
        {
            yield return statement;
        }
    }

    private static CsExpression[] Capacity(ChainShape shape)
    {
        var added = shape.Plan.Stages.SkipWhile(one => one.Operator == OperatorKind.Select).ToList();
        var counted = !shape.Compact && shape.Upstream is null && shape.Plan.TypeParameters.Length > 0
            && (shape.Plan.Root is RootKind.Array or RootKind.List || shape.OverGenerated)
            && added.Count > 0 && added.All(one => Adds(one.Operator));
        return counted
            ? [WrappedTerminal.More(
                WrappedTerminal.Length(shape), added.Count, WrappedTerminal.Overflows(shape, added.Count))]
            : EmptyStart.Capacity(shape);
    }

    private static bool Adds(OperatorKind op) => op is OperatorKind.Append or OperatorKind.Prepend;

    private static IEnumerable<CsStatement> Fused(ChainShape shape, CsExpression list)
    {
        var body = new List<CsStatement>();
        var current = FusedLoop.Stages(shape, false, body);
        body.Add(Cs.Statement(list.Member("Add").Call(Cs.Id(current))));
        return FusedLoop.Over(shape, body, link => OperandBuilder.Appended(shape, link, list));
    }
}
