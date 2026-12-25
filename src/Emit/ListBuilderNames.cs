using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class ListBuilderNames
{
    public const string Container = "ListBuilders";
    public const string Builder = "Builder";
    public const string Scratch = "Scratch";
    public const string Segments = "Segments";
    public const string Element = "T";

    public const int ScratchLength = 8;
    public const int SegmentsLength = 27;

    public const string Used = "_used";
    public const string Full = "_full";
    public const string Count = "_count";
    public const string Current = "_current";
    public const string First = "_first";
    public const string Held = "_held";
    public const string Rented = "Rented";

    private const string CompilerServices = "global::System.Runtime.CompilerServices.";

    public static CsType Item => Cs.TypeParameter(Element);

    public static CsType SpanOf(CsType element) => Cs.Generic("global::System.Span", element);

    public static CsType BuilderOf(CsType element) => Cs.Generic(Container + "." + Builder, element);

    public static CsType ScratchOf(CsType element) => Cs.Generic(Container + "." + Scratch, element);

    public static CsExpression ScratchSpan(CsType element, CsExpression scratch) =>
        Spanned(ScratchOf(element), element, scratch, ScratchLength);

    public static CsType SegmentsOf(CsType element) => Cs.Generic(Container + "." + Segments, element);

    public static CsExpression RentedSpan(CsType element, CsExpression held) => NodeFactory
        .TypeReference(BuilderOf(element))
        .Member(Rented)
        .Call(NodeFactory.Ref(held));

    public static CsExpression HeldSpan(CsExpression held) =>
        Spanned(Cs.Generic(Segments, Item), Cs.Array(Item, 1), held, SegmentsLength);

    public static CsExpression Skipped(CsType type, string name) => NodeFactory
        .TypeReference(Cs.Type(CompilerServices + "Unsafe"))
        .Member("SkipInit")
        .Call(NodeFactory.Out(NodeFactory.Declaration(type, name)));

    public static CsExpression This(string field) => NodeFactory.This().Member(field);

    public static CsExpression System(string type) => NodeFactory.TypeReference(Cs.Type("global::System." + type));

    public static CsExpression Pool => NodeFactory
        .TypeReference(Cs.Generic("global::System.Buffers.ArrayPool", Item))
        .Member("Shared");

    public static CsExpression HoldsReferences(CsType element) => NodeFactory
        .Generic(CompilerServices + "RuntimeHelpers", "IsReferenceOrContainsReferences", element)
        .Call();

    public static CsAttribute Inlining(string option) => Cs.Attribute(
        Cs.Type(CompilerServices + "MethodImplAttribute"),
        Cs.AttributeArgument(
            NodeFactory.TypeReference(Cs.Type(CompilerServices + "MethodImplOptions")).Member(option)));

    public static CsAttribute InlineArray(int length) =>
        Cs.Attribute(Cs.Type(CompilerServices + "InlineArrayAttribute"), Cs.AttributeArgument(Cs.Literal(length)));

    // The conversion of an inline array to a span as C# 12 lowers it, written out for a consumer on C# 11.
    private static CsExpression Spanned(CsType buffer, CsType element, CsExpression held, int length)
    {
        var first = NodeFactory.TypeReference(Cs.Type(CompilerServices + "Unsafe")).Member("As") with
        {
            TypeArguments = new Values<CsType>([buffer, element]),
        };
        return NodeFactory.TypeReference(Cs.Type("global::System.Runtime.InteropServices.MemoryMarshal"))
            .Member("CreateSpan")
            .Call(NodeFactory.Ref(first.Call(NodeFactory.Ref(held))), Cs.Literal(length));
    }
}
