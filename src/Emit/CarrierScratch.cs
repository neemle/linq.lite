using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// An exact-length array or a set the carrier keeps between calls, cleared and bounded when the carrier is released.
internal static class CarrierScratch
{
    public const int RetainBytes = 65536;
    public const int RetainEntries = 4096;

    private const string ClassName = "Scratch";
    private const string Take = "Take";
    private const string Release = "Release";
    private const string TakeSet = "TakeSet";
    private const string ReleaseSet = "ReleaseSet";
    private const string Kept = "kept";
    private const string Length = "length";
    private const string Used = "used";
    private const string Held = "held";
    private const string Set = "global::System.Collections.Generic.HashSet";

    private static readonly CsType Element = Cs.TypeParameter("T");

    public static IReadOnlyList<ScratchUse> Uses(ChainShape shape, int from, int to) =>
    [
        .. Enumerable.Range(from, to - from)
            .SelectMany(stage => StageForms.Of(shape.Plan.Stages[stage].Operator).Scratch(shape, stage)),
    ];

    public static string Field(ScratchUse use) => "_" + use.Name;

    public static string UsedField(ScratchUse use) => "_" + use.Name + "Used";

    public static TypeBuilder<FileBuilder> Fields(TypeBuilder<FileBuilder> type, ScratchUse use)
    {
        var held = use.Set ? Cs.Generic(Set, use.Element) : Cs.Array(use.Element);
        type = type.Field(Cs.Nullable(held), Field(use)).Internal().End();
        return use.Set ? type : type.Field(Cs.Type("int"), UsedField(use)).Internal().End();
    }

    public static CsExpression TakenArray(CsExpression chain, ScratchUse use, CsExpression length) =>
        Cs.Id(ClassName).Member(Take).Call(NodeFactory.Ref(chain.Member(Field(use))), length);

    public static CsExpression TakenSet(CsExpression chain, ScratchUse use) =>
        Cs.Id(ClassName).Member(TakeSet).Call(NodeFactory.Ref(chain.Member(Field(use))));

    public static CsStatement Released(CsExpression chain, ScratchUse use) => Cs.Statement(use.Set
        ? Cs.Id(ClassName).Member(ReleaseSet).Call(NodeFactory.Ref(chain.Member(Field(use))))
        : Cs.Id(ClassName).Member(Release)
            .Call(NodeFactory.Ref(chain.Member(Field(use))), chain.Member(UsedField(use))));

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape)
    {
        if (Uses(shape, 0, shape.Plan.Stages.Length).Count == 0)
        {
            return [];
        }

        var type = Cs.Document(Emitter.Version).Class(ClassName).Modifier("file").Static();
        return [Sets(Arrays(type)).End().Build().Types[0]];
    }

    private static TypeBuilder<FileBuilder> Arrays(TypeBuilder<FileBuilder> type)
    {
        var held = Cs.Id(Held);
        var length = Cs.Id(Length);
        var array = Cs.Array(Element);
        var small = Cs.Binary(
            CsOperator.OrElse,
            Cs.Binary(CsOperator.Equal, held, Cs.Literal(null)),
            Cs.Binary(CsOperator.LessThan, held.Member("Length"), length));
        type = type.Method(array, Take).Internal().Static().Generic("T")
            .Parameter(Cs.Nullable(array), Kept, "ref").Parameter(Cs.Type("int"), Length)
            .Body(
            [
                Cs.If(
                    Cs.Binary(CsOperator.Equal, length, Cs.Literal(0)),
                    Cs.Body(Cs.Return(NodeFactory.Generic("global::System.Array", "Empty", Element).Call()))),
                Cs.Local(Cs.Nullable(array), Held, Cs.Id(Kept)),
                Cs.If(
                    small,
                    Cs.Body(Cs.Statement(Cs.Assign(
                        Cs.Id(Kept), Cs.Assign(held, NodeFactory.NewArray(Element, length)))))),
                Cs.Return(NodeFactory.NullForgiving(held)),
            ])
            .End();
        return Releasing(type, array);
    }

    private static TypeBuilder<FileBuilder> Releasing(TypeBuilder<FileBuilder> type, CsType array)
    {
        var held = Cs.Id(Held);
        var holdsReferences = NodeFactory
            .TypeReference(Cs.Type("global::System.Runtime.CompilerServices.RuntimeHelpers"))
            .Member("IsReferenceOrContainsReferences") with
        { TypeArguments = new Values<CsType>([Element]) };
        var size = NodeFactory.TypeReference(Cs.Type("global::System.Runtime.CompilerServices.Unsafe"))
            .Member("SizeOf") with
        { TypeArguments = new Values<CsType>([Element]) };
        var bytes = Cs.Binary(
            CsOperator.Multiply, NodeFactory.Cast(Cs.Type("long"), held.Member("Length")), size.Call());
        return type.Method(Cs.Type("void"), Release).Internal().Static().Generic("T")
            .Parameter(Cs.Nullable(array), Kept, "ref").Parameter(Cs.Type("int"), Used)
            .Body(
            [
                Cs.Local(Cs.Nullable(array), Held, Cs.Id(Kept)),
                Cs.If(Cs.Binary(CsOperator.Equal, held, Cs.Literal(null)), Cs.Body(Cs.Return())),
                Cs.If(
                    holdsReferences.Call(),
                    Cs.Body(Cs.Statement(NodeFactory.TypeReference(Cs.Type("global::System.Array")).Member("Clear")
                        .Call(held, Cs.Literal(0), Cs.Id(Used))))),
                Cs.If(
                    Cs.Binary(CsOperator.GreaterThan, bytes, Cs.Literal(RetainBytes)),
                    Cs.Body(Cs.Statement(Cs.Assign(Cs.Id(Kept), Cs.Literal(null))))),
            ])
            .End();
    }

    private static TypeBuilder<FileBuilder> Sets(TypeBuilder<FileBuilder> type)
    {
        var set = Cs.Generic(Set, Element);
        var held = Cs.Id(Held);
        type = type.Method(set, TakeSet).Internal().Static().Generic("T")
            .Parameter(Cs.Nullable(set), Kept, "ref")
            .Body(
            [
                Cs.Local(Cs.Nullable(set), Held, Cs.Id(Kept)),
                Cs.If(
                    Cs.Binary(CsOperator.Equal, held, Cs.Literal(null)),
                    Cs.Body(Cs.Statement(Cs.Assign(Cs.Id(Kept), Cs.Assign(held, NodeFactory.New(set)))))),
                Cs.Return(NodeFactory.NullForgiving(held)),
            ])
            .End();
        return type.Method(Cs.Type("void"), ReleaseSet).Internal().Static().Generic("T")
            .Parameter(Cs.Nullable(set), Kept, "ref")
            .Body(
            [
                Cs.Local(Cs.Nullable(set), Held, Cs.Id(Kept)),
                Cs.If(Cs.Binary(CsOperator.Equal, held, Cs.Literal(null)), Cs.Body(Cs.Return())),
                Cs.Statement(held.Member("Clear").Call()),
                Cs.If(
                    Cs.Binary(
                        CsOperator.GreaterThan,
                        held.Member("EnsureCapacity").Call(Cs.Literal(0)),
                        Cs.Literal(RetainEntries)),
                    Cs.Body(Cs.Statement(Cs.Assign(Cs.Id(Kept), Cs.Literal(null))))),
            ])
            .End();
    }
}
