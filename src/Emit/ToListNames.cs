using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class ToListNames
{
    public static CsType Span(CsType element) => Cs.Generic("global::System.ReadOnlySpan", element);

    public static CsExpression SharedPool(CsType element) =>
        NodeFactory.TypeReference(Cs.Generic("global::System.Buffers.ArrayPool", element)).Member("Shared");

    public static CsExpression Marshal(string method) =>
        NodeFactory.TypeReference(Cs.Type("global::System.Runtime.InteropServices.CollectionsMarshal")).Member(method);

    public static CsExpression HoldsReferences(CsType element) =>
        (NodeFactory.TypeReference(Cs.Type("global::System.Runtime.CompilerServices.RuntimeHelpers")).Member("IsReferenceOrContainsReferences") with
        {
            TypeArguments = new Values<CsType>([element]),
        }).Call();
}
