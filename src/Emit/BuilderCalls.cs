using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The segmented builder as the reference uses it: over a scratch buffer on the stack, filled one Add at a time.
internal static class BuilderCalls
{
    public static IEnumerable<CsStatement> Created(CsType element, string scratch, string builder)
    {
        yield return Cs.Local(ListBuilderNames.ScratchOf(element), scratch, NodeFactory.Default());
        var create = NodeFactory.TypeReference(ListBuilderNames.BuilderOf(element)).Member("Create");
        yield return Cs.Var(builder, create.Call(Cs.Id(scratch)));
    }

    public static CsStatement Added(ChainShape shape, CsExpression builder, CsExpression source) => Cs.ForEach(
        Wrapping.Element(shape),
        FusedLoop.Item,
        source,
        Cs.Body(Cs.Statement(builder.Member("Add").Call(Cs.Id(FusedLoop.Item)))));
}
