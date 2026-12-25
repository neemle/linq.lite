using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// What the emitters read of an array, over the one element of a Repeat and its count.
internal static class RepeatItems
{
    public const string Name = "RepeatItems";
    public const string ToArray = "ToArray";

    private const string Item = "T";
    private const string Element = "_element";
    private const string Count = "_count";
    private const string Left = "_left";
    private const string Array = "array";

    private static CsType Held => Cs.TypeParameter(Item);

    public static CsTypeDeclaration Declaration(ChainShape shape)
    {
        var element = Cs.Id(Element);
        var type = Cs.Document(Emitter.Version).Struct(Name).Modifier("file").ReadOnly().Generic(Item);
        type = RootItems.Held(type, (Held, Element), (Cs.Int, Count))
            .Add(RootItems.Getter(Cs.Int, RootItems.Length, Cs.Id(Count)))
            .Add(RootItems.Indexer(Held, element))
            .Add(RootItems.Enumerated(Cs.Type(RootItems.Walk), element, Cs.Id(Count)));
        type = shape.Emission == TerminalEmission.RepeatToArray ? type.Add(Copied(shape.Plan.Optimized)) : type;
        type = shape.Wraps ? Wrapped(type) : type;
        var count = Cs.Id("count");
        var left = Arithmetic.Difference(Cs.Id(Count), count);
        type = RootNarrowing.Members(shape, Cs.Generic(Name, Held), [element, left], [element, count])
            .Aggregate(type, (built, member) => built.Add(member));
        return Walk(type).End().Build().Types[0];
    }

    private static TypeBuilder<FileBuilder> Wrapped(TypeBuilder<FileBuilder> type)
    {
        var element = Cs.Id(Element);
        var count = Cs.Id(Count);
        var segment = Cs.Id(RootItems.Destination).Member("Slice").Call(Cs.Literal(0), count);
        return type
            .Add(RootItems.Method(
                Cs.Type("void"),
                RootItems.CopyTo,
                [new CsParameter(Cs.Generic("global::System.Span", Held), RootItems.Destination)],
                Cs.Statement(segment.Member("Fill").Call(element))))
            .Add(RootItems.Method(
                Cs.Generic("IEnumerable", Held),
                RootItems.Rebuilt,
                [],
                Cs.Return(ForeignList.Linq(nameof(RootKind.Repeat)).Call(element, count))));
    }

    private static CsMethod Copied(bool optimized)
    {
        var element = Cs.Id(Element);
        var fill = NodeFactory.TypeReference(Cs.Type("global::System.Array")).Member("Fill");
        return RootItems.Method(
            Cs.Array(Held),
            ToArray,
            [],
            Cs.Local(Cs.Array(Held), Array, NodeFactory.NewArray(Held, Cs.Id(Count))),
            Cs.If(
                optimized
                    ? Cs.Binary(CsOperator.NotEqual, element, Cs.Literal(null))
                    : Cs.Unary(CsOperator.Not, NullTest.Of(optimized, Held, element)),
                Cs.Body(Cs.Statement(fill.Call(Cs.Id(Array), element)))),
            Cs.Return(Cs.Id(Array)));
    }

    private static TypeBuilder<FileBuilder> Walk(TypeBuilder<FileBuilder> type)
    {
        var left = Cs.Id(Left);
        return type.Struct(RootItems.Walk).Public()
            .Field(Held, Element).Private().ReadOnly().End()
            .Field(Cs.Int, Left).Private().End()
            .Constructor().Public()
            .Parameter(Held, Element[1..])
            .Parameter(Cs.Int, Left[1..])
            .Body(
                Cs.Statement(Cs.Assign(Cs.Id(Element), Cs.Id(Element[1..]))),
                Cs.Statement(Cs.Assign(left, Cs.Id(Left[1..]))))
            .End()
            .Add(RootItems.Getter(Held, "Current", Cs.Id(Element)))
            .Add(RootItems.MoveNext(
                Cs.Binary(CsOperator.Equal, left, Cs.Literal(0)),
                Cs.Statement(Arithmetic.Previous(left))))
            .End();
    }
}
