using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class ListBuilderMembers
{
    private const string Item = "item";
    private const string Segment = "segment";
    private const string Segments = "segments";
    private const string Index = "i";

    public static TypeBuilder<TypeBuilder<FileBuilder>> Create(
        TypeBuilder<TypeBuilder<FileBuilder>> type,
        CsType item,
        CsType span)
    {
        var self = Cs.Generic(ListBuilderNames.Builder, item);
        var builder = Cs.Id("builder");
        var scratch = Cs.Id("scratch");
        return type.Method(self, "Create").Public().Static()
            .Parameter(span, "scratch", null, null)
            .Body(
                Cs.Local(self, "builder", NodeFactory.Default()),
                Cs.Statement(Cs.Assign(builder.Member(ListBuilderNames.First), scratch)),
                Cs.Statement(Cs.Assign(builder.Member(ListBuilderNames.Current), scratch)),
                Cs.Return(builder))
            .End();
    }

    public static TypeBuilder<TypeBuilder<FileBuilder>> Add(TypeBuilder<TypeBuilder<FileBuilder>> type, CsType item)
    {
        var current = Cs.Id("current");
        var used = Cs.Id("used");
        var store = Cs.Body(
            Cs.Statement(Cs.Assign(NodeFactory.Index(current, used), Cs.Id(Item))),
            Cs.Statement(Cs.Assign(
                ListBuilderNames.This(ListBuilderNames.Used),
                Cs.Binary(CsOperator.Add, used, Cs.Literal(1)))),
            Cs.Return());
        return type.Method(Cs.Type("void"), "Add").Public().Attribute(ListBuilderNames.Inlining("AggressiveInlining"))
            .Parameter(item, Item, null, null)
            .Body(
                Cs.Var("current", ListBuilderNames.This(ListBuilderNames.Current)),
                Cs.Var("used", ListBuilderNames.This(ListBuilderNames.Used)),
                Cs.If(Cs.Binary(CsOperator.LessThan, used, current.Member("Length")), store),
                Cs.Statement(Cs.Id("Grow").Call(Cs.Id(Item))))
            .End();
    }

    public static TypeBuilder<TypeBuilder<FileBuilder>> Grow(TypeBuilder<TypeBuilder<FileBuilder>> type, CsType item)
    {
        var length = Cs.Id("length");
        var held = ListBuilderNames.This(ListBuilderNames.Held);
        var count = ListBuilderNames.This(ListBuilderNames.Count);
        var half = Cs.Binary(CsOperator.Divide, ListBuilderNames.System("Array").Member("MaxLength"), Cs.Literal(2));
        var doubled = ListBuilderNames.System("Math").Member("Max")
            .Call(Cs.Literal(16), Cs.Binary(CsOperator.Multiply, length, Cs.Literal(2)));
        var size = NodeFactory.Conditional(
            Cs.Binary(CsOperator.GreaterThan, length, half),
            ListBuilderNames.System("Array").Member("MaxLength"),
            doubled);
        var segment = Cs.Id(Segment);
        var stored = NodeFactory.Index(NodeFactory.Cast(SegmentSpan(item), held), count);
        return type.Method(Cs.Type("void"), "Grow").Private().Attribute(ListBuilderNames.Inlining("NoInlining"))
            .Parameter(item, Item, null, null)
            .Body(
                Cs.Var("length", ListBuilderNames.This(ListBuilderNames.Current).Member("Length")),
                Cs.Var(Segment, ListBuilderNames.Pool.Member("Rent").Call(size)),
                Cs.Statement(Cs.Assign(stored, segment)),
                Cs.Statement(Cs.Assign(count, Cs.Binary(CsOperator.Add, count, Cs.Literal(1)))),
                Cs.Statement(Cs.Assign(
                    ListBuilderNames.This(ListBuilderNames.Full),
                    Cs.Binary(CsOperator.Add, ListBuilderNames.This(ListBuilderNames.Full), length))),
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
                Cs.Var("count", Total()),
                Cs.Var("list", NodeFactory.New(listType, Cs.Id("count"))),
                Cs.Statement(ToListNames.Marshal("SetCount").Call(list, Cs.Id("count"))),
                Cs.Statement(Cs.Id("CopyTo").Call(ToListNames.Marshal("AsSpan").Call(list))),
                Cs.Return(list))
            .End();
    }

    // The list is made for what is buffered and for `more` elements, which the caller stores behind it.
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
        Arrayed(type.Method(Cs.Array(item, 1), "ToArray").Public(), item, Total());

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
                Cs.Var("count", total),
                Cs.If(Cs.Binary(CsOperator.Equal, count, Cs.Literal(0)), Cs.Body(Cs.Return(empty.Call()))),
                Cs.Var("array", allocate.Call(count)),
                Cs.Statement(Cs.Id("CopyTo").Call(array)),
                Cs.Return(array))
            .End();
    }

    public static TypeBuilder<TypeBuilder<FileBuilder>> CopyTo(TypeBuilder<TypeBuilder<FileBuilder>> type, CsType item)
    {
        var destination = Cs.Id("destination");
        var last = ListBuilderNames.This(ListBuilderNames.Current).Member("Slice")
            .Call(Cs.Literal(0), ListBuilderNames.This(ListBuilderNames.Used)).Member("CopyTo").Call(destination);
        return type.Method(Cs.Type("void"), "CopyTo").Private()
            .Parameter(ListBuilderNames.SpanOf(item), "destination", null, null)
            .Body(
                Cs.If(
                    Cs.Binary(CsOperator.GreaterThan, ListBuilderNames.This(ListBuilderNames.Count), Cs.Literal(0)),
                    Cs.Body([.. Earlier(item)])),
                Cs.Statement(last))
            .End();
    }

    public static TypeBuilder<TypeBuilder<FileBuilder>> Dispose(
        TypeBuilder<TypeBuilder<FileBuilder>> type,
        CsType item)
    {
        var count = ListBuilderNames.This(ListBuilderNames.Count);
        var segment = Cs.Id(Segment);
        var index = Cs.Id(Index);
        var cleared = NodeFactory.Conditional(
            Cs.Binary(CsOperator.LessThan, index, Cs.Binary(CsOperator.Subtract, count, Cs.Literal(1))),
            segment.Member("Length"),
            ListBuilderNames.This(ListBuilderNames.Used));
        var body = Cs.Body(
            Cs.Var(Segment, NodeFactory.Index(Cs.Id(Segments), index)),
            Cs.Statement(ListBuilderNames.System("Array").Member("Clear").Call(segment, Cs.Literal(0), cleared)),
            Cs.Statement(ListBuilderNames.Pool.Member("Return").Call(segment, Cs.Literal(false))));
        var loop = Cs.For(
            Cs.ForVar(Index, Cs.Literal(0)),
            Cs.Binary(CsOperator.LessThan, index, count),
            new Values<CsExpression>([Cs.PostIncrement(index)]),
            body);
        return type.Method(Cs.Type("void"), "Dispose").Public()
            .Body(
                Cs.Var(Segments, NodeFactory.Cast(SegmentSpan(item), ListBuilderNames.This(ListBuilderNames.Held))),
                loop)
            .End();
    }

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
        var bound = Cs.Binary(
            CsOperator.Subtract,
            ListBuilderNames.This(ListBuilderNames.Count),
            Cs.Literal(1));
        yield return Cs.Statement(first.Member("CopyTo").Call(destination));
        yield return Cs.Statement(Cs.Assign(destination, destination.Member("Slice").Call(first.Member("Length"))));
        yield return Cs.Var(
            Segments,
            NodeFactory.Cast(SegmentSpan(item), ListBuilderNames.This(ListBuilderNames.Held)));
        yield return Cs.For(
            Cs.ForVar(Index, Cs.Literal(0)),
            Cs.Binary(CsOperator.LessThan, index, bound),
            new Values<CsExpression>([Cs.PostIncrement(index)]),
            Cs.Body(
                Cs.Var(Segment, NodeFactory.Index(segments, index)),
                Cs.Statement(Whole(item, segment).Member("CopyTo").Call(destination)),
                Cs.Statement(Cs.Assign(destination, destination.Member("Slice").Call(segment.Member("Length"))))));
    }

    private static CsExpression Whole(CsType item, CsExpression segment) =>
        NodeFactory.New(ListBuilderNames.SpanOf(item), segment);

    private static CsType SegmentSpan(CsType item) =>
        ListBuilderNames.SpanOf(Cs.Array(item, 1));
}
