using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class ToListNames
{
    public static CsExpression Marshal(string method) =>
        NodeFactory.TypeReference(Cs.Type("global::System.Runtime.InteropServices.CollectionsMarshal")).Member(method);
}
