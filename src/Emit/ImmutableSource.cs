using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Where and Select of ImmutableArrayExtensions: a default instance throws, then its array goes to System.Linq's own.
internal static class ImmutableSource
{
    public const string Name = "immutable";

    private const string Marshal = "global::System.Runtime.InteropServices.ImmutableCollectionsMarshal";

    public static CsExpression Array(CsExpression immutable) =>
        NodeFactory.TypeReference(Cs.Type(Marshal)).Member("AsArray").Call(immutable);

    public static bool Taken(ChainShape shape, int stage) =>
        stage == 0 && shape.Plan is { Root: RootKind.Array, Collection: not null };

    public static IEnumerable<CsStatement> Opened(ChainShape shape, int stage)
    {
        if (!Taken(shape, stage))
        {
            yield break;
        }

        var immutable = Cs.Id(Name);
        yield return Cs.Statement(Cs.Assign(Cs.Id("_"), immutable.Member("Length")));
        yield return Cs.Local(
            shape.SignatureSequence(0),
            shape.SourceName(0),
            NodeFactory.NullForgiving(Array(immutable)));
    }
}
