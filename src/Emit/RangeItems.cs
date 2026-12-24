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

    public static CsTypeDeclaration Declaration(ChainShape shape)
    {
        var start = Cs.Id(Start);
        var length = NodeFactory.Unchecked(Cs.Binary(CsOperator.Subtract, Cs.Id(End), start));
        var element = NodeFactory.Unchecked(Cs.Binary(CsOperator.Add, start, Cs.Id(RootItems.Index)));
        var type = Cs.Document(Emitter.Version).Struct(Name).Modifier("file").ReadOnly();
        type = RootItems.Held(type, (Cs.Int, Start), (Cs.Int, End))
            .Add(RootItems.Getter(Cs.Int, RootItems.Length, length))
            .Add(RootItems.Indexer(Cs.Int, element))
            .Add(RootItems.Enumerated(Cs.Type(RootItems.Walk), start, Cs.Id(End)));
        type = shape.Emission switch
        {
            TerminalEmission.RangeContains => type.Add(Searched()),
            TerminalEmission.RangeToArray or TerminalEmission.RangeToList => type.Add(RangeFill.Method()),
            _ => type,
        };
        var count = Cs.Id("count");
        var moved = NodeFactory.Unchecked(Cs.Binary(CsOperator.Add, start, count));
        type = RootNarrowing.Members(shape, Cs.Type(Name), [moved, Cs.Id(End)], [start, moved])
            .Aggregate(type, (built, member) => built.Add(member));
        return Walk(type).End().Build().Types[0];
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

    private static TypeBuilder<FileBuilder> Walk(TypeBuilder<FileBuilder> type)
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
            .Add(RootItems.Getter(Cs.Int, "Current", current))
            .Add(RootItems.MoveNext(
                Cs.Binary(CsOperator.Equal, next, Cs.Id(End)),
                Cs.Statement(Cs.Assign(current, next)),
                Cs.Statement(Cs.Assign(next, step))))
            .End();
    }
}
