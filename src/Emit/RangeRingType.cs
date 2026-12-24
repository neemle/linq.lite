using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The last elements of a source without a count: an array that grows as Queue<T> grows and is kept for the next call.
internal static class RangeRingType
{
    public const string Slots = "RangeSlots";
    public const string Slot = "Held";
    public const string Take = "Take";
    public const string Keep = "Keep";
    public const string Pass = "Pass";
    public const string Feed = "Feed";
    public const string At = "At";
    public const string Release = "Release";

    private const int KeptLength = 1024;

    private const string Name = "RangeRing";
    private const string Items = "_items";
    private const string First = "_first";
    private const string Held = "_held";
    private const string Seen = "_seen";
    private const string Append = "Append";
    private const string Grow = "Grow";
    private const string Item = "item";
    private const string Limit = "limit";
    private const string Value = "value";
    private const string SlotName = "slot";

    private static readonly CsType Element = Cs.TypeParameter("T");

    public static CsType Of(CsType element) => Cs.Generic(Name, element);

    // Generic, so that a site of the caller's type parameters keeps one array for each element type.
    public static CsExpression SlotOf(CsType element, int link) =>
        NodeFactory.GenericName(Slots, [element]).Member(Slot + link);

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape)
    {
        var links = shape.Uniform
            ? [.. shape.RangeLinks]
            : shape.Plans.SelectMany(plan => plan.Forms)
                .Where(form => form.Value is RangeForm.KeepsLast or RangeForm.HoldsBack)
                .Select(form => form.Key).Distinct().Order().ToList();
        if (links.Count == 0)
        {
            yield break;
        }

        var slots = Cs.Document(Emitter.Version).Class(Slots).Modifier("file").Static().Generic("T");
        foreach (var link in links)
        {
            slots = slots.Field(Cs.Nullable(Cs.Array(Element)), Slot + link).Internal().Static().End();
        }

        yield return slots.End().Build().Types[0];
        yield return Ring().End().Build().Types[0];
    }

    private static TypeBuilder<FileBuilder> Ring()
    {
        var type = Cs.Document(Emitter.Version).Struct(Name).Modifier("file").Generic("T")
            .Field(Cs.Nullable(Cs.Array(Element)), Items).Private().End()
            .Field(Cs.Type("int"), First).Private().End()
            .Field(Cs.Type("int"), Held).Private().End()
            .Field(Cs.Type("int"), Seen).Private().End();
        type = Method(type, "void", Take).Parameter(Cs.Nullable(Cs.Array(Element)), SlotName, "ref")
            .Body(Set(Items, SlotStripes.Exchange(Cs.Id(SlotName)))).End();
        type = Kept(type);
        type = Passed(type);
        type = Appended(type);
        type = Grown(type);
        type = Fed(type);
        return Released(Read(type));
    }

    private static TypeBuilder<FileBuilder> Kept(TypeBuilder<FileBuilder> type) => Method(type, "void", Keep)
        .Parameter(Element, Item)
        .Parameter(Cs.Type("int"), Limit)
        .Body(
        [
            Set(Seen, NodeFactory.Checked(Plus(This(Seen), 1))),
            Cs.If(Room(), Cs.Body(Cs.Statement(Cs.Id(Append).Call(Cs.Id(Item), Cs.Id(Limit))), Cs.Return())),
            .. Replacing(),
        ])
        .End();

    private static TypeBuilder<FileBuilder> Passed(TypeBuilder<FileBuilder> type) => Method(type, "bool", Pass)
        .Parameter(Element, Item)
        .Parameter(Cs.Type("int"), Limit)
        .Parameter(Element, Value, "out")
        .Body(
        [
            Cs.If(
                Cs.Binary(CsOperator.Equal, Cs.Id(Limit), Cs.Literal(0)),
                Cs.Body(Cs.Statement(Cs.Assign(Cs.Id(Value), Cs.Id(Item))), Cs.Return(Cs.Literal(true)))),
            Cs.If(
                Room(),
                Cs.Body(
                    Cs.Statement(Cs.Id(Append).Call(Cs.Id(Item), Cs.Id(Limit))),
                    Cs.Statement(Cs.Assign(Cs.Id(Value), NodeFactory.NullForgiving(NodeFactory.Default()))),
                    Cs.Return(Cs.Literal(false)))),
            Cs.Statement(Cs.Assign(Cs.Id(Value), Slotted(This(First)))),
            .. Replacing(),
            Cs.Return(Cs.Literal(true)),
        ])
        .End();

    private static TypeBuilder<FileBuilder> Appended(TypeBuilder<FileBuilder> type)
    {
        var full = Cs.Binary(
            CsOperator.OrElse,
            Cs.Binary(CsOperator.Equal, This(Items), Cs.Literal(null)),
            Cs.Binary(CsOperator.Equal, This(Held), This(Items).Member("Length")));
        return type.Method(Cs.Type("void"), Append).Private()
            .Parameter(Element, Item)
            .Parameter(Cs.Type("int"), Limit)
            .Body(
                Cs.If(full, Cs.Body(Cs.Statement(Cs.Id(Grow).Call(Cs.Id(Limit))))),
                Cs.Statement(Cs.Assign(Slotted(This(Held)), Cs.Id(Item))),
                Set(Held, Plus(This(Held), 1)))
            .End();
    }

    private static TypeBuilder<FileBuilder> Grown(TypeBuilder<FileBuilder> type)
    {
        var doubled = Cs.Binary(CsOperator.Multiply, Cs.Literal(2L), This(Held));
        var capped = Bound("Min", doubled, ListBuilderNames.System("Array").Member("MaxLength"));
        var least = Bound("Max", Cs.Literal(4L), Bound("Max", Cs.Binary(CsOperator.Add, This(Held), Cs.Literal(1L)),
            capped));
        var size = NodeFactory.Cast(Cs.Type("int"), Bound("Min", Cs.Id(Limit), least));
        var resized = ListBuilderNames.System("Array").Member("Resize").Call(NodeFactory.Ref(This(Items)), size);
        return type.Method(Cs.Type("void"), Grow).Private()
            .Attribute(SiteBuilder.Impl("NoInlining"))
            .Parameter(Cs.Type("int"), Limit)
            .Body(Cs.Statement(resized))
            .End();
    }

    private static TypeBuilder<FileBuilder> Fed(TypeBuilder<FileBuilder> type)
    {
        var end = Cs.Id("end");
        var past = Cs.Id("past");
        var start = Cs.Id("start");
        var value = end.Member("Value");
        return Method(type, "int", Feed)
            .Parameter(Cs.Type("global::System.Range"), "range")
            .Body(
                Cs.Var("end", Cs.Id("range").Member("End")),
                Cs.Var("start", Cs.Binary(CsOperator.Subtract, This(Seen), This(Held))),
                Cs.Var("past", NodeFactory.Conditional(
                    end.Member("IsFromEnd"),
                    Cs.Binary(CsOperator.Subtract, This(Seen), value),
                    Bound("Min", This(Seen), value))),
                Cs.Return(NodeFactory.Conditional(
                    Cs.Binary(CsOperator.LessThanOrEqual, past, start),
                    Cs.Literal(0),
                    Cs.Binary(CsOperator.Subtract, past, start))))
            .End();
    }

    private static TypeBuilder<FileBuilder> Read(TypeBuilder<FileBuilder> type)
    {
        var offset = Cs.Id("offset");
        var left = Cs.Id("left");
        var wrapped = NodeFactory.Conditional(
            Cs.Binary(CsOperator.LessThan, offset, left),
            Cs.Binary(CsOperator.Add, This(First), offset),
            Cs.Binary(CsOperator.Subtract, offset, left));
        return type.Method(Element, At).Public()
            .Parameter(Cs.Type("int"), "offset")
            .Body(
                Cs.Var("left", Cs.Binary(CsOperator.Subtract, This(Held), This(First))),
                Cs.Return(Slotted(wrapped)))
            .End();
    }

    private static TypeBuilder<FileBuilder> Released(TypeBuilder<FileBuilder> type)
    {
        var items = This(Items);
        var dropped = Cs.Binary(
            CsOperator.OrElse,
            Cs.Binary(CsOperator.Equal, items, Cs.Literal(null)),
            Cs.Binary(CsOperator.GreaterThan, items.Member("Length"), Cs.Literal(KeptLength)));
        var holds = NodeFactory.Generic(
            "global::System.Runtime.CompilerServices.RuntimeHelpers", "IsReferenceOrContainsReferences", Element);
        var cleared = ListBuilderNames.System("Array").Member("Clear").Call(items, Cs.Literal(0), This(Held));
        return Method(type, "void", Release)
            .Parameter(Cs.Nullable(Cs.Array(Element)), SlotName, "ref")
            .Body(
                Cs.If(dropped, Cs.Body(Cs.Return())),
                Cs.If(holds.Call(), Cs.Body(Cs.Statement(cleared))),
                SlotStripes.Release(Cs.Id(SlotName), items))
            .End();
    }

    private static CsStatement[] Replacing() =>
    [
        Cs.Statement(Cs.Assign(Slotted(This(First)), Cs.Id(Item))),
        Set(First, NodeFactory.Conditional(
            Cs.Binary(CsOperator.Equal, Plus(This(First), 1), Cs.Id(Limit)), Cs.Literal(0), Plus(This(First), 1))),
    ];

    private static MethodBuilder<TypeBuilder<FileBuilder>> Method(
        TypeBuilder<FileBuilder> type,
        string result,
        string name) => type.Method(Cs.Type(result), name).Public();

    private static CsExpression Room() => Cs.Binary(CsOperator.LessThan, This(Held), Cs.Id(Limit));

    private static CsExpression Slotted(CsExpression index) =>
        NodeFactory.Index(NodeFactory.NullForgiving(This(Items)), index);

    private static CsStatement Set(string field, CsExpression value) => Cs.Statement(Cs.Assign(This(field), value));

    private static CsExpression This(string field) => ListBuilderNames.This(field);

    private static CsExpression Plus(CsExpression value, int more) =>
        Cs.Binary(CsOperator.Add, value, Cs.Literal(more));

    private static CsExpression Bound(string method, CsExpression left, CsExpression right) =>
        ListBuilderNames.System("Math").Member(method).Call(left, right);
}
