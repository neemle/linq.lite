using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// A window with no other link, which System.Linq holds as a collection over the storage and copies from in bulk.
internal sealed class BareWindow(SourceKind kind, string typed, CsExpression start, CsExpression length)
{
    private const string Ranged = "WindowRange";

    private static CsExpression Items => Cs.Id(CoreNames.Items);

    private CsType Element => TypeText.Parse(typed);

    private bool Stored => kind is not (SourceKind.Range or SourceKind.Repeat);

    private CsType Read => Cs.Generic("global::System.ReadOnlySpan", Element);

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

    public CsExpression Length => length;

    public CsExpression At(CsExpression position) => kind switch
    {
        SourceKind.Range => Arithmetic.Sum(Arithmetic.Sum(Items, start), position),
        SourceKind.Repeat => Items,
        _ => NodeFactory.Index(Items, Arithmetic.Sum(start, position)),
    };

    public CsExpression Holds(TerminalArgument argument)
    {
        var given = Cs.Id(argument.Name);
        var value = argument.TypeText == typed && !typed.EndsWith(']') ? given : NodeFactory.Cast(Element, given);
        return kind switch
        {
            SourceKind.Range => Cs.Binary(
                CsOperator.LessThan,
                NodeFactory.Unsigned(Arithmetic.Difference(value, Arithmetic.Sum(Items, start))),
                NodeFactory.Unsigned(length)),
            SourceKind.Repeat => SinkSyntax.Comparer("EqualityComparer", Element).Member("Equals").Call(Items, value),
            _ => Cs.Binary(CsOperator.GreaterThanOrEqual, Found(value), Cs.Literal(0)),
        };
    }

    private CsExpression Found(CsExpression value) => NodeFactory
        .Generic("global::System.MemoryExtensions", "IndexOf", Element)
        .Call(Span(), value, Cs.Literal(null));

    private CsStatement Repeated(CsExpression destination)
    {
        var filled = Cs.Statement(destination.Member("Fill").Call(Items));
        return SinkValues.NeverNull(Element)
            ? filled
            : SinkSyntax.When(SinkSyntax.Not(SinkValues.IsNull(Element, Items)), filled);
    }

    private CsExpression Span() => kind == SourceKind.Array
        ? NodeFactory.New(Read, Items, start, length)
        : ToListNames.Marshal("AsSpan").Call(Items).Member("Slice").Call(start, length);
}
