using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// A window with no other link, which System.Linq holds as a collection over the storage and copies from in bulk.
internal sealed class BareWindow(SourceKind kind, CsType element, CsExpression start, CsExpression length)
{
    private const string Ranged = "WindowRange";

    private static CsExpression Items => Cs.Id(CoreNames.Items);

    private bool Stored => kind is not (SourceKind.Range or SourceKind.Repeat);

    private CsType Read => Cs.Generic("global::System.ReadOnlySpan", element);

    public IEnumerable<CsTypeDeclaration> Helpers => kind switch
    {
        SourceKind.Range => [Cs.Document(Emitter.Version).Class(Ranged).Modifier("file").Static()
            .Add(RangeFill.Method()).End().Build().Types[0]],
        SourceKind.Repeat => SinkValues.Helpers(),
        _ => [],
    };

    public CsExpression List(CsType type) => Stored ? NodeFactory.New(type) : NodeFactory.New(type, length);

    public CsStatement Copy(CsExpression destination) => kind switch
    {
        SourceKind.Range => Cs.Statement(Cs.Id(Ranged).Member(RangeFill.Name)
            .Call(destination, Arithmetic.Sum(Items, start))),
        SourceKind.Repeat => Repeated(destination),
        _ => Cs.Statement(Span().Member("CopyTo").Call(destination)),
    };

    private CsStatement Repeated(CsExpression destination)
    {
        var filled = Cs.Statement(destination.Member("Fill").Call(Items));
        return SinkValues.NeverNull(element)
            ? filled
            : SinkSyntax.When(SinkSyntax.Not(SinkValues.IsNull(element, Items)), filled);
    }

    private CsExpression Span() => kind == SourceKind.Array
        ? NodeFactory.New(Read, Items, start, length)
        : ToListNames.Marshal("AsSpan").Call(Items).Member("Slice").Call(start, length);
}
