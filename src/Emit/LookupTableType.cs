using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// System.Linq's Lookup hashing, call for call, over kept arrays: seven buckets at every start, the same growth.
internal static class LookupTableType
{
    public const string Name = "LookupTable";
    public const string Reset = "Reset";
    public const string Find = "Find";
    public const string FindOrAdd = "FindOrAdd";
    public const string Key = "Key";
    public const string Count = "Count";
    public const string Release = "Release";

    private const int FirstSize = 7;
    private const int RetainLength = 4096;

    private const string Buckets = "_buckets";
    private const string Keys = "_keys";
    private const string Hashes = "_hashes";
    private const string Next = "_next";
    private const string Size = "_size";
    private const string Comparer = "_comparer";
    private const string Hash = "Hash";
    private const string Resize = "Resize";
    private const string Array = "global::System.Array";
    private const string Equality = "global::System.Collections.Generic.EqualityComparer";
    private const string EqualityInterface = "global::System.Collections.Generic.IEqualityComparer";

    private static readonly CsType Element = Cs.TypeParameter("TKey");

    public static CsType Of(CsType key) => Cs.Generic(Name, key);

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape) =>
        Enumerable.Range(0, shape.Plan.Stages.Length)
            .Any(stage => StageForms.Of(shape.Plan.Stages[stage].Operator) is ILookupForm)
            ? [Declaration()]
            : [];

    public static CsTypeDeclaration Declaration()
    {
        var ints = Cs.Array(Cs.Type("int"));
        var type = Cs.Document(Emitter.Version).Class(Name).Modifier("file").Sealed().Generic("TKey")
            .Field(ints, Buckets).Private()
            .Initialize(NodeFactory.NewArray(Cs.Type("int"), Cs.Literal(FirstSize))).End()
            .Field(Cs.Array(Element), Keys).Private()
            .Initialize(NodeFactory.NewArray(Element, Cs.Literal(FirstSize))).End()
            .Field(ints, Hashes).Private()
            .Initialize(NodeFactory.NewArray(Cs.Type("int"), Cs.Literal(FirstSize))).End()
            .Field(ints, Next).Private()
            .Initialize(NodeFactory.NewArray(Cs.Type("int"), Cs.Literal(FirstSize))).End()
            .Field(Cs.Type("int"), Size).Private().End()
            .Field(Cs.Nullable(Cs.Generic(EqualityInterface, Element)), Comparer).Private().End()
            .Field(Cs.Type("int"), Count).Internal().End();
        return Released(Resized(Added(Found(Hashed(Started(type)))))).End().Build().Types[0];
    }

    private static TypeBuilder<FileBuilder> Started(TypeBuilder<FileBuilder> type)
    {
        var given = Cs.Id("comparer");
        var standard = NodeFactory.TypeReference(Cs.Generic(Equality, Element)).Member("Default");
        return type.Method(Cs.Type("void"), Reset).Internal()
            .Parameter(Cs.Nullable(Cs.Generic(EqualityInterface, Element)), "comparer")
            .Body(
            [
                Set(Cs.Id(Comparer), Cs.Binary(CsOperator.Coalesce, given, standard)),
                Set(Cs.Id(Size), Cs.Literal(FirstSize)),
                Set(Cs.Id(Count), Cs.Literal(0)),
                Cleared(Cs.Id(Buckets), Cs.Literal(FirstSize)),
            ])
            .End();
    }

    private static TypeBuilder<FileBuilder> Hashed(TypeBuilder<FileBuilder> type)
    {
        var key = Cs.Id("key");
        var comparer = NodeFactory.NullForgiving(Cs.Id(Comparer));
        var masked = Cs.Binary(
            CsOperator.BitwiseAnd, comparer.Member("GetHashCode").Call(key), Cs.Literal(int.MaxValue));
        return type.Method(Cs.Type("int"), Hash).Private()
            .Parameter(Element, "key")
            .Body(Cs.Return(NodeFactory.Conditional(
                Cs.Binary(CsOperator.Equal, key, Cs.Literal(null)), Cs.Literal(0), masked)))
            .End();
    }

    private static TypeBuilder<FileBuilder> Found(TypeBuilder<FileBuilder> type) => type
        .Method(Cs.Type("int"), Find).Internal()
        .Parameter(Element, "key")
        .Body(
        [
            Cs.Local(Cs.Type("int"), "hash", Cs.Id(Hash).Call(Cs.Id("key"))),
            .. Searched(),
            Cs.Return(Cs.Literal(-1)),
        ])
        .End();

    // From the newest group of the bucket; Equals only where the stored hash is the same, the stored key first.
    private static CsStatement[] Searched()
    {
        var group = Cs.Id("group");
        var same = Cs.Binary(
            CsOperator.AndAlso,
            Cs.Binary(CsOperator.Equal, At(Hashes, group), Cs.Id("hash")),
            NodeFactory.NullForgiving(Cs.Id(Comparer)).Member("Equals").Call(At(Keys, group), Cs.Id("key")));
        var bucket = Cs.Binary(
            CsOperator.Modulo,
            NodeFactory.Cast(Cs.Type("uint"), Cs.Id("hash")),
            NodeFactory.Cast(Cs.Type("uint"), Cs.Id(Size)));
        return
        [
            Cs.Local(Cs.Type("int"), "group", Cs.Binary(CsOperator.Subtract, At(Buckets, bucket), Cs.Literal(1))),
            Cs.While(
                Cs.Binary(CsOperator.GreaterThanOrEqual, group, Cs.Literal(0)),
                Cs.Body(
                    Cs.If(same, Cs.Body(Cs.Return(group))),
                    Set(group, Cs.Binary(CsOperator.Subtract, At(Next, group), Cs.Literal(1))))),
        ];
    }

    private static TypeBuilder<FileBuilder> Added(TypeBuilder<FileBuilder> type)
    {
        var bucket = Cs.Id("bucket");
        var added = Cs.Id("added");
        var count = Cs.Id(Count);
        return type.Method(Cs.Type("int"), FindOrAdd).Internal()
            .Parameter(Element, "key")
            .Body(
            [
                Cs.Local(Cs.Type("int"), "hash", Cs.Id(Hash).Call(Cs.Id("key"))),
                .. Searched(),
                Cs.If(
                    Cs.Binary(CsOperator.Equal, count, Cs.Id(Size)),
                    Cs.Body(Cs.Statement(Cs.Id(Resize).Call()))),
                Cs.Local(Cs.Type("int"), "bucket", Cs.Binary(CsOperator.Modulo, Cs.Id("hash"), Cs.Id(Size))),
                Cs.Local(Cs.Type("int"), "added", count),
                Set(count, Cs.Binary(CsOperator.Add, count, Cs.Literal(1))),
                Set(At(Keys, added), Cs.Id("key")),
                Set(At(Hashes, added), Cs.Id("hash")),
                Set(At(Next, added), At(Buckets, bucket)),
                Set(At(Buckets, bucket), Cs.Binary(CsOperator.Add, added, Cs.Literal(1))),
                Cs.Return(added),
            ])
            .End();
    }

    private static TypeBuilder<FileBuilder> Resized(TypeBuilder<FileBuilder> type)
    {
        var size = Cs.Id("size");
        var group = Cs.Id("group");
        var bucket = Cs.Id("bucket");
        var doubled = Cs.Binary(
            CsOperator.Add, Cs.Binary(CsOperator.Multiply, Cs.Id(Count), Cs.Literal(2)), Cs.Literal(1));
        var small = Cs.Binary(CsOperator.LessThan, Cs.Id(Buckets).Member("Length"), size);
        return type.Method(Cs.Type("void"), Resize).Private()
            .Body(
            [
                Cs.Local(Cs.Type("int"), "size", NodeFactory.Checked(doubled)),
                Cs.If(
                    small,
                    Cs.Body(
                        Grown(Buckets, size),
                        Grown(Keys, size),
                        Grown(Hashes, size),
                        Grown(Next, size))),
                Cleared(Cs.Id(Buckets), size),
                Set(Cs.Id(Size), size),
                Cs.Local(Cs.Type("int"), "group", Cs.Literal(0)),
                Cs.While(
                    Cs.Binary(CsOperator.LessThan, group, Cs.Id(Count)),
                    Cs.Body(
                        Cs.Local(Cs.Type("int"), "bucket",
                            Cs.Binary(CsOperator.Modulo, At(Hashes, group), size)),
                        Set(At(Next, group), At(Buckets, bucket)),
                        Set(At(Buckets, bucket), Cs.Binary(CsOperator.Add, group, Cs.Literal(1))),
                        Set(group, Cs.Binary(CsOperator.Add, group, Cs.Literal(1))))),
            ])
            .End();
    }

    private static TypeBuilder<FileBuilder> Released(TypeBuilder<FileBuilder> type)
    {
        var large = Cs.Binary(
            CsOperator.GreaterThan, Cs.Id(Buckets).Member("Length"), Cs.Literal(RetainLength));
        CsStatement[] dropped =
        [
            .. new[] { Buckets, Hashes, Next }.Select(name =>
                Set(Cs.Id(name), NodeFactory.NewArray(Cs.Type("int"), Cs.Literal(FirstSize)))),
            Set(Cs.Id(Keys), NodeFactory.NewArray(Element, Cs.Literal(FirstSize))),
        ];
        type = type.Method(Cs.Type("void"), Release).Internal()
            .Body(
            [
                Cleared(Cs.Id(Keys), Cs.Id(Count)),
                Set(Cs.Id(Count), Cs.Literal(0)),
                Set(Cs.Id(Comparer), Cs.Literal(null)),
                Cs.If(large, Cs.Body(dropped)),
            ])
            .End();
        return type.Method(Element, Key).Internal()
            .Parameter(Cs.Type("int"), "group")
            .Body(Cs.Return(At(Keys, Cs.Id("group"))))
            .End();
    }

    private static CsExpression At(string name, CsExpression index) => NodeFactory.Index(Cs.Id(name), index);

    private static CsStatement Set(CsExpression target, CsExpression value) =>
        Cs.Statement(Cs.Assign(target, value));

    private static CsStatement Cleared(CsExpression array, CsExpression length) => Cs.Statement(
        NodeFactory.TypeReference(Cs.Type(Array)).Member("Clear").Call(array, Cs.Literal(0), length));

    private static CsStatement Grown(string name, CsExpression size) => Cs.Statement(
        NodeFactory.TypeReference(Cs.Type(Array)).Member("Resize").Call(NodeFactory.Ref(Cs.Id(name)), size));
}
