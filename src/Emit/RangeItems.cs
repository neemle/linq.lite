using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// What the emitters read of an array, over the two bounds of a Range; the end may wrap, so no bound is ordered.
internal static class RangeItems
{
    public const string Name = "RangeItems";
    public const string Contains = "Contains";

    private const string Start = "_start";
    private const string End = "_end";
    private const string Next = "_next";
    private const string Current = "_current";
    private const string Value = "value";
    private const string Item = "T";
    private const string Converter = "Of";

    public static CsType Type(CsType? element) => element is null ? Cs.Type(Name) : Cs.Generic(Name, element);

    public static CsTypeDeclaration Declaration(ChainShape shape)
    {
        var start = Cs.Id(Start);
        var length = NodeFactory.Unchecked(Cs.Binary(CsOperator.Subtract, Cs.Id(End), start));
        var element = NodeFactory.Unchecked(Cs.Binary(CsOperator.Add, start, Cs.Id(RootItems.Index)));
        var type = Cs.Document(Emitter.Version).Struct(Name).Modifier("file").ReadOnly();
        type = shape.IsGeneric ? type.Generic(Item).Add(Converted()) : type;
        var read = shape.IsGeneric ? Cs.TypeParameter(Item) : Cs.Int;
        type = RootItems.Held(type, (Cs.Int, Start), (Cs.Int, End))
            .Add(RootItems.Getter(Cs.Int, RootItems.Length, length))
            .Add(RootItems.Indexer(read, Read(shape, element)))
            .Add(RootItems.Enumerated(Cs.Type(RootItems.Walk), start, Cs.Id(End)));
        type = shape.Emission switch
        {
            TerminalEmission.RangeContains => type.Add(Searched()),
            TerminalEmission.RangeToArray or TerminalEmission.RangeToList => type.Add(RangeFill.Method()),
            _ => type,
        };
        type = shape.Wraps ? Wrapped(type, shape, read) : type;
        var count = Cs.Id("count");
        var moved = NodeFactory.Unchecked(Cs.Binary(CsOperator.Add, start, count));
        type = RootNarrowing.Members(shape, Type(shape.IsGeneric ? read : null), [moved, Cs.Id(End)], [start, moved])
            .Aggregate(type, (built, member) => built.Add(member));
        return Walk(type, shape, read).End().Build().Types[0];
    }

    private static CsMethod Searched()
    {
        var start = Cs.Id(Start);
        var past = NodeFactory.Unsigned(Cs.Binary(CsOperator.Subtract, Cs.Id(Value), start));
        var length = NodeFactory.Unsigned(Cs.Binary(CsOperator.Subtract, Cs.Id(End), start));
        return RootItems.Method(
            Cs.Bool,
            Contains,
            [new CsParameter(Cs.Int, Value)],
            Cs.Return(Cs.Binary(CsOperator.LessThan, past, length)));
    }

    // What the parts around a Range ask of it: the fill of its segment, its values and the call that made it.
    private static TypeBuilder<FileBuilder> Wrapped(TypeBuilder<FileBuilder> type, ChainShape shape, CsType read)
    {
        var start = Cs.Id(Start);
        var length = Cs.Id(RootItems.Length);
        type = shape.Plan.Terminal.Kind == TerminalKind.Contains && !shape.IsGeneric ? type.Add(Searched()) : type;
        var made = ForeignList.Linq(nameof(RootKind.Range)).Call(start, length);
        var rebuilt = shape.IsGeneric
            ? NodeFactory.Cast(Cs.Generic("IEnumerable", read), NodeFactory.Cast(Cs.Type("object"), made))
            : made;
        var destination = Cs.Id(RootItems.Destination);
        var written = shape.IsGeneric ? Retyped(destination, length) : destination.Member("Slice")
            .Call(Cs.Literal(0), length);
        return type.Add(RangeFill.Method())
            .Add(RootItems.Method(
                Cs.Type("void"),
                RootItems.CopyTo,
                [new CsParameter(Cs.Generic("global::System.Span", read), RootItems.Destination)],
                Cs.Statement(Cs.Id(RangeFill.Name).Call(written, start))))
            .Add(RootItems.Method(
                Cs.Generic("IEnumerable", read),
                RootItems.Rebuilt,
                [],
                Cs.Return(rebuilt)));
    }

    private static CsExpression Retyped(CsExpression destination, CsExpression length)
    {
        var marshal = NodeFactory.TypeReference(Cs.Type("global::System.Runtime.InteropServices.MemoryMarshal"));
        var typed = NodeFactory.TypeReference(Cs.Type("global::System.Runtime.CompilerServices.Unsafe"))
            .Member("As") with
        {
            TypeArguments = new Values<CsType>([Cs.TypeParameter(Item), Cs.Int]),
        };
        var first = NodeFactory.Ref(marshal.Member("GetReference").Call(destination));
        return marshal.Member("CreateSpan").Call(NodeFactory.Ref(typed.Call(first)), length);
    }

    private static CsExpression Read(ChainShape shape, CsExpression value) =>
        shape.IsGeneric ? Cs.Id(Converter).Call(value) : value;

    private static CsMethod Converted()
    {
        var item = Cs.TypeParameter(Item);
        var type = Cs.Type("global::System.Runtime.CompilerServices.Unsafe");
        var typed = NodeFactory.TypeReference(type).Member("As") with
        {
            TypeArguments = new Values<CsType>([Cs.Int, item]),
        };
        var body = Cs.Return(typed.Call(NodeFactory.Ref(Cs.Id(Value))));
        return RootItems.Method(item, Converter, [new CsParameter(Cs.Int, Value)], body) with
        {
            Modifiers = new Values<string>(["private", "static"]),
        };
    }

    private static TypeBuilder<FileBuilder> Walk(TypeBuilder<FileBuilder> type, ChainShape shape, CsType read)
    {
        var next = Cs.Id(Next);
        var current = Cs.Id(Current);
        var step = NodeFactory.Unchecked(Cs.Binary(CsOperator.Add, next, Cs.Literal(1)));
        var walk = type.Struct(RootItems.Walk).Public()
            .Field(Cs.Int, Next).Private().End()
            .Field(Cs.Int, End).Private().ReadOnly().End()
            .Field(Cs.Int, Current).Private().End();
        return walk
            .Constructor().Public()
            .Parameter(Cs.Int, Next[1..])
            .Parameter(Cs.Int, End[1..])
            .Body(
                Cs.Statement(Cs.Assign(next, Cs.Id(Next[1..]))),
                Cs.Statement(Cs.Assign(Cs.Id(End), Cs.Id(End[1..]))),
                Cs.Statement(Cs.Assign(current, Cs.Literal(0))))
            .End()
            .Add(RootItems.Getter(read, "Current", Read(shape, current)))
            .Add(RootItems.MoveNext(
                Cs.Binary(CsOperator.Equal, next, Cs.Id(End)),
                Cs.Statement(Cs.Assign(current, next)),
                Cs.Statement(Cs.Assign(next, step))))
            .End();
    }
}
