using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A list is made for what is buffered and for `more` elements; a Concat part is sized before the array is made.
internal static class ListBuilderMembers
{
    private const string Item = "item";
    private const string Segment = "segment";
    private const string Segments = "segments";
    private const string Index = "i";

    // Each field by its own store: `this = default` would clear the whole builder a second time on every call.
    public static TypeBuilder<TypeBuilder<FileBuilder>> Constructor(
        TypeBuilder<TypeBuilder<FileBuilder>> type,
        CsType span,
        CsType spans)
    {
        var scratch = Cs.Id("scratch");
        return type.Constructor().Public()
            .Parameter(span, "scratch")
            .Parameter(spans, "held")
            .Body(
                Set(ListBuilderNames.First, scratch),
                Set(ListBuilderNames.Current, scratch),
                Set(ListBuilderNames.Held, Cs.Id("held")),
                Set(ListBuilderNames.Used, Cs.Literal(0)),
                Set(ListBuilderNames.Full, Cs.Literal(0)),
                Set(ListBuilderNames.Count, Cs.Literal(0)))
            .End();
    }

    // The span over the inline array of the caller, made here where T[] is written for any element type.
    public static TypeBuilder<TypeBuilder<FileBuilder>> Rented(
        TypeBuilder<TypeBuilder<FileBuilder>> type,
        CsType segments,
        CsType spans) =>
        type.Method(spans, ListBuilderNames.Rented).Public().Static()
            .Parameter(segments, "held", "scoped ref", null)
            .Body(Cs.Return(ListBuilderNames.HeldSpan(Cs.Id("held"))))
            .End();

    private static CsStatement Set(string field, CsExpression value) =>
        Cs.Statement(Cs.Assign(ListBuilderNames.This(field), value));

    public static TypeBuilder<TypeBuilder<FileBuilder>> Add(TypeBuilder<TypeBuilder<FileBuilder>> type, CsType item)
    {
        var current = Cs.Id("current");
        var used = Cs.Id("used");
        var store = Cs.Body(
            Cs.Statement(Cs.Assign(NodeFactory.Index(current, used), Cs.Id(Item))),
            Cs.Statement(Cs.Assign(
                ListBuilderNames.This(ListBuilderNames.Used),
                Arithmetic.Sum(used, Cs.Literal(1)))),
            Cs.Return());
        return type.Method(Cs.Type("void"), "Add").Public().Attribute(ListBuilderNames.Inlining("AggressiveInlining"))
            .Parameter(item, Item, "ref", null)
            .Body(
                Cs.Local(ListBuilderNames.SpanOf(item), "current", ListBuilderNames.This(ListBuilderNames.Current)),
                NodeFactory.Int("used", ListBuilderNames.This(ListBuilderNames.Used)),
                Cs.If(Cs.Binary(CsOperator.LessThan, NodeFactory.Unsigned(used), Room(current)), store),
                Cs.Statement(Cs.Id("Grow").Call(Cs.Id(Item))))
            .End();
    }

    public static TypeBuilder<TypeBuilder<FileBuilder>> Grow(TypeBuilder<TypeBuilder<FileBuilder>> type, CsType item)
    {
        var length = Cs.Id("length");
        var count = ListBuilderNames.This(ListBuilderNames.Count);
        var half = Cs.Binary(CsOperator.Divide, ListBuilderNames.System("Array").Member("MaxLength"), Cs.Literal(2));
        var doubled = ListBuilderNames.System("Math").Member("Max")
            .Call(Cs.Literal(16), Arithmetic.Product(length, Cs.Literal(2)));
        var size = NodeFactory.Conditional(
            Cs.Binary(CsOperator.GreaterThan, length, half),
            ListBuilderNames.System("Array").Member("MaxLength"),
            doubled);
        var segment = Cs.Id(Segment);
        var stored = NodeFactory.Index(ListBuilderNames.This(ListBuilderNames.Held), count);
        var full = Cs.Id("full");
        var past = Cs.Binary(CsOperator.GreaterThan, full, ListBuilderNames.System("Array").Member("MaxLength"));
        var exhausted = Cs.Throw(NodeFactory.New(Cs.Type("global::System.OutOfMemoryException")));
        return type.Method(Cs.Type("void"), "Grow").Private().Attribute(ListBuilderNames.Inlining("NoInlining"))
            .Parameter(item, Item, null, null)
            .Body(
                NodeFactory.Int("length", ListBuilderNames.This(ListBuilderNames.Current).Member("Length")),
                NodeFactory.Int("full", Arithmetic.Sum(ListBuilderNames.This(ListBuilderNames.Full), length)),
                Cs.If(past, Cs.Body(exhausted)),
                Cs.Local(Cs.Array(item, 1), Segment, ListBuilderNames.Pool.Member("Rent").Call(size)),
                Cs.Statement(Cs.Assign(stored, segment)),
                Cs.Statement(Cs.Assign(count, Arithmetic.Sum(count, Cs.Literal(1)))),
                Cs.Statement(Cs.Assign(ListBuilderNames.This(ListBuilderNames.Full), full)),
                Cs.Statement(Cs.Assign(ListBuilderNames.This(ListBuilderNames.Current), segment)),
                Cs.Statement(Cs.Assign(NodeFactory.Index(segment, Cs.Literal(0)), Cs.Id(Item))),
                Cs.Statement(Cs.Assign(ListBuilderNames.This(ListBuilderNames.Used), Cs.Literal(1))))
            .End();
    }

    public static TypeBuilder<TypeBuilder<FileBuilder>> ToList(TypeBuilder<TypeBuilder<FileBuilder>> type, CsType item)
    {
        var listType = Cs.Generic("global::System.Collections.Generic.List", item);
        var list = Cs.Id("list");
        return type.Method(listType, "ToList").Public()
            .Body(
                NodeFactory.Int("count", NodeFactory.Unchecked(Total())),
                Cs.Local(listType, "list", NodeFactory.New(listType, Cs.Id("count"))),
                Cs.Statement(ToListNames.Marshal("SetCount").Call(list, Cs.Id("count"))),
                Cs.Statement(Cs.Id("CopyTo").Call(ToListNames.Marshal("AsSpan").Call(list))),
                Cs.Return(list))
            .End();
    }

    public static TypeBuilder<TypeBuilder<FileBuilder>> ToListWithRoom(
        TypeBuilder<TypeBuilder<FileBuilder>> type,
        CsType item)
    {
        var listType = Cs.Generic("global::System.Collections.Generic.List", item);
        var list = Cs.Id("list");
        var count = NodeFactory.Checked(Cs.Binary(CsOperator.Add, Total(), Cs.Id("more")));
        return type.Method(listType, "ToList").Public()
            .Parameter(Cs.Type("int"), "more", null, null)
            .Body(
                Cs.Var("count", count),
                Cs.Var("list", NodeFactory.New(listType, Cs.Id("count"))),
                Cs.Statement(ToListNames.Marshal("SetCount").Call(list, Cs.Id("count"))),
                Cs.Statement(Cs.Id("CopyTo").Call(ToListNames.Marshal("AsSpan").Call(list))),
                Cs.Return(list))
            .End();
    }

    public static TypeBuilder<TypeBuilder<FileBuilder>> ToArray(
        TypeBuilder<TypeBuilder<FileBuilder>> type,
        CsType item) =>
        Arrayed(type.Method(Cs.Array(item, 1), "ToArray").Public(), item, NodeFactory.Unchecked(Total()));

    public static TypeBuilder<TypeBuilder<FileBuilder>> ToArrayWithRoom(
        TypeBuilder<TypeBuilder<FileBuilder>> type,
        CsType item) =>
        Arrayed(
            type.Method(Cs.Array(item, 1), "ToArray").Public().Parameter(Cs.Type("int"), "more", null, null),
            item,
            NodeFactory.Checked(Cs.Binary(CsOperator.Add, Total(), Cs.Id("more"))));

    private static TypeBuilder<TypeBuilder<FileBuilder>> Arrayed(
        MethodBuilder<TypeBuilder<TypeBuilder<FileBuilder>>> method,
        CsType item,
        CsExpression total)
    {
        var count = Cs.Id("count");
        var array = Cs.Id("array");
        var empty = NodeFactory.Generic("global::System.Array", "Empty", item);
        var allocate = NodeFactory.Generic("global::System.GC", "AllocateUninitializedArray", item);
        return method
            .Body(
                NodeFactory.Int("count", total),
                Cs.If(Cs.Binary(CsOperator.Equal, count, Cs.Literal(0)), Cs.Body(Cs.Return(empty.Call()))),
                Cs.Local(Cs.Array(item, 1), "array", allocate.Call(count)),
                Cs.Statement(Cs.Id("CopyTo").Call(array)),
                Cs.Return(array))
            .End();
    }

    public static TypeBuilder<TypeBuilder<FileBuilder>> Size(TypeBuilder<TypeBuilder<FileBuilder>> type) =>
        type.Method(Cs.Type("int"), "Size").Public().Body(Cs.Return(Total())).End();

    public static TypeBuilder<TypeBuilder<FileBuilder>> CopyTo(
        TypeBuilder<TypeBuilder<FileBuilder>> type,
        CsType item,
        bool shared)
    {
        var destination = Cs.Id("destination");
        var last = ListBuilderNames.This(ListBuilderNames.Current).Member("Slice")
            .Call(Cs.Literal(0), ListBuilderNames.This(ListBuilderNames.Used)).Member("CopyTo").Call(destination);
        var method = type.Method(Cs.Type("void"), "CopyTo");
        return (shared ? method.Public() : method.Private())
            .Parameter(ListBuilderNames.SpanOf(item), "destination", null, null)
            .Body(
                Cs.If(
                    Cs.Binary(CsOperator.GreaterThan, ListBuilderNames.This(ListBuilderNames.Count), Cs.Literal(0)),
                    Cs.Body([.. Earlier(item)])),
                Cs.Statement(last))
            .End();
    }

    public static TypeBuilder<TypeBuilder<FileBuilder>> Dispose(TypeBuilder<TypeBuilder<FileBuilder>> type)
    {
        var item = ListBuilderNames.Item;
        var count = ListBuilderNames.This(ListBuilderNames.Count);
        var segment = Cs.Id(Segment);
        var index = Cs.Id(Index);
        var cleared = NodeFactory.Conditional(
            Cs.Binary(CsOperator.LessThan, index, Arithmetic.Difference(count, Cs.Literal(1))),
            segment.Member("Length"),
            ListBuilderNames.This(ListBuilderNames.Used));
        var clear = ListBuilderNames.System("Array").Member("Clear").Call(segment, Cs.Literal(0), cleared);
        var body = Cs.Body(
            Cs.Local(Cs.Array(item, 1), Segment, NodeFactory.Index(Cs.Id(Segments), index)),
            Cs.If(ListBuilderNames.HoldsReferences(item), Cs.Body(Cs.Statement(clear))),
            Cs.Statement(ListBuilderNames.Pool.Member("Return").Call(segment, Cs.Literal(false))));
        var loop = Cs.For(
            NodeFactory.Counter(Index, Cs.Literal(0)),
            Cs.Binary(CsOperator.LessThan, index, count),
            new Values<CsExpression>([Arithmetic.Next(index)]),
            body);
        return type.Method(Cs.Type("void"), "Dispose").Public()
            .Body(
                Cs.Var(Segments, ListBuilderNames.This(ListBuilderNames.Held)),
                loop)
            .End();
    }

    private static CsExpression Room(CsExpression current) => NodeFactory.Unsigned(current.Member("Length"));

    private static CsExpression Total() => Cs.Binary(
        CsOperator.Add,
        ListBuilderNames.This(ListBuilderNames.Full),
        ListBuilderNames.This(ListBuilderNames.Used));

    private static IEnumerable<CsStatement> Earlier(CsType item)
    {
        var destination = Cs.Id("destination");
        var segments = Cs.Id(Segments);
        var segment = Cs.Id(Segment);
        var first = ListBuilderNames.This(ListBuilderNames.First);
        var index = Cs.Id(Index);
        var bound = Arithmetic.Difference(ListBuilderNames.This(ListBuilderNames.Count), Cs.Literal(1));
        yield return Cs.Statement(first.Member("CopyTo").Call(destination));
        yield return Cs.Statement(Cs.Assign(destination, destination.Member("Slice").Call(first.Member("Length"))));
        yield return Cs.Var(Segments, ListBuilderNames.This(ListBuilderNames.Held));
        yield return Cs.For(
            NodeFactory.Counter(Index, Cs.Literal(0)),
            Cs.Binary(CsOperator.LessThan, index, bound),
            new Values<CsExpression>([Arithmetic.Next(index)]),
            Cs.Body(
                Cs.Local(Cs.Array(item, 1), Segment, NodeFactory.Index(segments, index)),
                Cs.Statement(Whole(item, segment).Member("CopyTo").Call(destination)),
                Cs.Statement(Cs.Assign(destination, destination.Member("Slice").Call(segment.Member("Length"))))));
    }

    private static CsExpression Whole(CsType item, CsExpression segment) =>
        NodeFactory.New(ListBuilderNames.SpanOf(item), segment);
}
