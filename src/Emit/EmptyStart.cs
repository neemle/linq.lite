using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Append or Prepend behind a filter or a cut gets the empty array System.Linq passed on: the carrier starts there.
internal static class EmptyStart
{
    private const string Empty = "empty";

    private const string Started = "started";

    // A chain with a Concat is left out: going back to System.Linq calls the links before the start again. Any of a
    // selected item is left out too: behind an empty array System.Linq counts it, behind a filter it selects it.
    public static bool Applies(ChainShape shape, int stage) => stage == shape.FirstWrapper
        && shape.IsItem(stage)
        && EmptyArray.OverArray(shape)
        && !shape.Layered
        && !shape.Plan.Stages.Any(one => one.ArgumentKind is ArgumentKind.Sequence or ArgumentKind.Range)
        && !(shape.Plan.Terminal.Kind == TerminalKind.Any
            && shape.Plan.Stages.Skip(stage).Any(one => one.ArgumentKind == ArgumentKind.Delegate));

    public static CsStatement Statement(
        ChainShape shape,
        int stage,
        CsExpression slot,
        System.Func<CsExpression, CsExpression> shared)
    {
        var empty = Cs.Id(Empty);
        var array = Cs.Array(TypeText.Parse(shape.SignatureText(stage)));
        var source = Cs.Id(shape.SourceName(stage));
        var found = Cs.Binary(
            CsOperator.AndAlso,
            NodeFactory.Is(source, Cs.DeclarationPattern(array, Empty)),
            Cs.Binary(CsOperator.Equal, empty.Member("Length"), Cs.Literal(0)));
        return Cs.If(found, Cs.Body([.. Starting(shape, stage, slot), Cs.Return(shared(Cs.Id(Started)))]));
    }

    private static IEnumerable<CsStatement> Starting(ChainShape shape, int stage, CsExpression slot)
    {
        var started = Cs.Id(Started);
        var taken = SlotStripes.Exchange(slot);
        yield return Cs.Local(
            shape.Carrier, Started, Cs.Binary(CsOperator.Coalesce, taken, NodeFactory.New(shape.Carrier)));
        yield return Cs.Statement(Cs.Assign(
            started.Member(ChainShape.SourceFieldName), EmptyArray.Result(shape, -1)));
        // A count stays in the carrier after a release, and no earlier link writes it on this way.
        foreach (var link in Enumerable.Range(0, stage).Where(shape.Counted))
        {
            var held = shape.Plan.Stages[link].Operator == OperatorKind.Take ? 1 : 0;
            yield return Cs.Statement(Cs.Assign(started.Member(shape.Field(link)), Cs.Literal(held)));
        }
    }
}
