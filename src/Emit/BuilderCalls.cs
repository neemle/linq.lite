using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The segmented builder as the reference uses it: over a scratch buffer on the stack, filled one Add at a time.
// The rented segments are held in a local of the method: a local is zero already, so nothing clears it again.
internal static class BuilderCalls
{
    private const string Held = "heldItem";

    public static IEnumerable<CsStatement> Created(CsType element, string scratch, string builder)
    {
        yield return Cs.Local(ListBuilderNames.ScratchOf(element), scratch, NodeFactory.Default());
        var segments = scratch + ListBuilderNames.Segments;
        yield return Cs.Statement(ListBuilderNames.Skipped(ListBuilderNames.SegmentsOf(element), segments));
        var span = ListBuilderNames.ScratchSpan(element, Cs.Id(scratch));
        var held = ListBuilderNames.RentedSpan(element, Cs.Id(segments));
        yield return Cs.Var(builder, NodeFactory.New(ListBuilderNames.BuilderOf(element), span, held));
    }

    public static CsStatement Added(ChainShape shape, CsExpression builder, CsExpression source) =>
        TypeSpelling.ForEach(
            Wrapping.Element(shape),
            FusedLoop.Item,
            source,
            Cs.Body(
                Cs.Local(Wrapping.Element(shape), Held, Cs.Id(FusedLoop.Item)),
                Add(builder, Cs.Id(Held))));

    public static CsStatement Add(CsExpression builder, CsExpression element) =>
        Cs.Statement(builder.Member("Add").Call(NodeFactory.Ref(element)));
}
