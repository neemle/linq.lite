using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The reference's segmented builder: a stack scratch filled one Add at a time; a local is zero already.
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
        var type = ListBuilderNames.BuilderOf(element);
        yield return Cs.Local(type, builder, NodeFactory.New(type, span, held));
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
