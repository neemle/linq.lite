using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// System.Linq's Lookup and Grouping, which are internal to it: the same objects, hashing and calls, the same growth.
internal static class GroupingType
{
    public const string Get = "Get";
    public const string Add = "Add";
    public const string Key = "Key";
    public const string Last = "Last";
    public const string Count = "Count";
    public const string Next = "_next";
    public const string Trimmed = "Trimmed";
    public const string Keep = "Keep";
    public const string Find = "Find";
    public const string Elements = "_elements";
    public const string Size = "_count";

    private const string Group = "Grouping";
    private const string Enumerator = "GroupingEnumerator";
    private const string Lookup = "GroupingLookup";

    private const int FirstSize = 7;

    // From .NET 11 on Lookup grows to HashHelpers.ExpandPrime(count), before that to count * 2 + 1.
    private const int PrimeMajor = 11;

    private const int LargestPrime = 2147483587;

    private const string Grown = "Grown";
    private const string Running = "s_runtimeMajor";

    // ExpandPrime's sizes from FirstSize on: a lookup resizes only when full, so it takes no other size.
    private static readonly int[] Primes =
    [
        17, 37, 89, 197, 431, 919, 1931, 4049, 8419, 17519, 36353, 75431, 156437, 324449, 672827, 1395263, 2893249,
        5999471, 11998949, 23997907, 47995853, 95991737, 191983481, 383966977, 767933981, 1535867969,
    ];

    private const string Stored = "_key";
    private const string Hash = "_hashCode";
    private const string Chain = "_hashNext";
    private const string Buckets = "_buckets";
    private const string Comparer = "_comparer";
    private const string Array = "_array";
    private const string At = "_index";

    private const string Arrays = "global::System.Array";
    private const string Collections = "global::System.Collections.Generic.";
    private const string Plain = "global::System.Collections.";

    private static readonly CsType KeyType = Cs.TypeParameter("TKey");

    private static readonly CsType Element = Cs.TypeParameter("TElement");

    public static CsType LookupOf(CsType key, CsType element) => Cs.Generic(Lookup, key, element);

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape)
    {
        var joined = shape.Plan.Stages.Any(stage => Joins(stage.Operator));
        return joined || shape.Plan.Stages.Any(stage => GroupForm.Is(stage.Operator))
            ? [Grouping(), Walker(), Table(joined, shape.Plan.Optimized, shape.Plan.Terminal.LinqMajor)]
            : [];
    }

    private static bool Joins(OperatorKind op) => op
        is OperatorKind.Join or OperatorKind.LeftJoin or OperatorKind.GroupJoin or OperatorKind.RightJoin;

    private static CsType Grouped => Cs.Generic(Group, KeyType, Element);

    private static CsType Listed => Cs.Generic(Collections + "IList", Element);

    private static CsType Collected => Cs.Generic(Collections + "ICollection", Element);

    private static CsType Walked => Cs.Generic(Collections + "IEnumerator", Element);

    private static CsTypeDeclaration Grouping()
    {
        var type = Cs.Document(Emitter.Version).Class(Group).Modifier("file").Sealed()
            .Generic("TKey").Generic("TElement")
            .Base(Cs.Generic("global::System.Linq.IGrouping", KeyType, Element))
            .Base(Listed)
            .Field(KeyType, Stored).Internal().ReadOnly().End()
            .Field(Cs.Type("int"), Hash).Internal().ReadOnly().End()
            .Field(Cs.Array(Element), Elements).Internal().End()
            .Field(Cs.Type("int"), Size).Internal().End()
            .Field(Cs.Nullable(Grouped), Chain).Internal().End()
            .Field(Cs.Nullable(Grouped), Next).Internal().End();
        type = Explicit(Filled(Made(type)));
        return type.End().Build().Types[0];
    }

    private static TypeBuilder<FileBuilder> Made(TypeBuilder<FileBuilder> type) => type
        .Constructor().Internal().Parameter(KeyType, "key").Parameter(Cs.Type("int"), "hash")
        .Body(
        [
            Set(Cs.Id(Stored), Cs.Id("key")),
            Set(Cs.Id(Hash), Cs.Id("hash")),
            Set(Cs.Id(Elements), Call(Arrays, "Empty", Element)),
        ])
        .End();

    private static TypeBuilder<FileBuilder> Filled(TypeBuilder<FileBuilder> type)
    {
        var count = Cs.Id(Size);
        var length = Cs.Id(Elements).Member("Length");
        var doubled = NodeFactory.Checked(Cs.Binary(CsOperator.Multiply, count, Cs.Literal(2)));
        var first = Cs.If(
            Cs.Binary(CsOperator.Equal, count, Cs.Literal(0)),
            Cs.Body(Set(Cs.Id(Elements), NodeFactory.NewArray(Element, Cs.Literal(1))))) with
        {
            Else = Cs.Block(Resized(doubled)),
        };
        type = type.Method(Cs.Type("void"), Add).Internal().Parameter(Element, "element")
            .Body(
            [
                Cs.If(Cs.Binary(CsOperator.Equal, length, count), Cs.Body(first)),
                Set(NodeFactory.Index(Cs.Id(Elements), count), Cs.Id("element")),
                Set(count, Arithmetic.Sum(count, Cs.Literal(1))),
            ])
            .End();
        return type.Method(Cs.Array(Element), Trimmed).Internal()
            .Body(
            [
                Cs.If(Cs.Binary(CsOperator.NotEqual, length, count), Cs.Body(Resized(count))),
                Cs.Return(Cs.Id(Elements)),
            ])
            .End();
    }

    private static TypeBuilder<FileBuilder> Explicit(TypeBuilder<FileBuilder> type)
    {
        var made = NodeFactory.New(
            Cs.Generic(Enumerator, Element), Cs.Id(Elements), Cs.Id(Size));
        type = type
            .Add(new CsProperty(KeyType, Key)
            {
                Modifiers = new Values<string>(["public"]),
                Accessors = new Values<CsAccessor>([Accessor("get", Cs.Return(Cs.Id(Stored)))]),
            })
            .Add(Property(Cs.Type("int"), Count, Collected, Cs.Id(Size)))
            .Add(Property(Cs.Type("bool"), "IsReadOnly", Collected, Cs.Literal(true)))
            .Add(Indexed())
            .Method(Walked, "GetEnumerator").Public().Body(Cs.Return(made)).End()
            .Add(NodeFactory.ExplicitInterfaceMethod(
                Cs.Type(Plain + "IEnumerator"), "GetEnumerator", Cs.Type(Plain + "IEnumerable"),
                Cs.Return(Cs.Id("GetEnumerator").Call())));
        return Refused(Searched(type));
    }

    private static TypeBuilder<FileBuilder> Searched(TypeBuilder<FileBuilder> type)
    {
        var item = Cs.Id("item");
        var found = Call(Arrays, "IndexOf", Cs.Id(Elements), item, Cs.Literal(0), Cs.Id(Size));
        var target = Cs.Array(Element);
        return type
            .Add(Member(Cs.Type("bool"), "Contains", Collected, [new CsParameter(Element, "item")],
                Cs.Return(Cs.Binary(CsOperator.GreaterThanOrEqual, found, Cs.Literal(0)))))
            .Add(Member(Cs.Type("int"), "IndexOf", Listed, [new CsParameter(Element, "item")], Cs.Return(found)))
            .Add(Member(
                Cs.Type("void"), "CopyTo", Collected,
                [new CsParameter(target, "array"), new CsParameter(Cs.Type("int"), "arrayIndex")],
                Cs.Statement(Call(
                    Arrays, "Copy", Cs.Id(Elements), Cs.Literal(0), Cs.Id("array"), Cs.Id("arrayIndex"),
                    Cs.Id(Size)))));
    }

    private static TypeBuilder<FileBuilder> Refused(TypeBuilder<FileBuilder> type)
    {
        var item = new CsParameter(Element, "item");
        var index = new CsParameter(Cs.Type("int"), "index");
        return type
            .Add(Member(Cs.Type("void"), Add, Collected, [item], Unsupported()))
            .Add(Member(Cs.Type("void"), "Clear", Collected, [], Unsupported()))
            .Add(Member(Cs.Type("bool"), "Remove", Collected, [item], Unsupported()))
            .Add(Member(Cs.Type("void"), "Insert", Listed, [index, item], Unsupported()))
            .Add(Member(Cs.Type("void"), "RemoveAt", Listed, [index], Unsupported()));
    }

    private static CsProperty Indexed()
    {
        var index = Cs.Id("index");
        var outside = Cs.Binary(
            CsOperator.GreaterThanOrEqual, NodeFactory.Unsigned(index), NodeFactory.Unsigned(Cs.Id(Size)));
        var thrown = Cs.Throw(NodeFactory.New(
            Cs.Type("global::System.ArgumentOutOfRangeException"), Cs.Literal("index")));
        return new CsProperty(Element, "this")
        {
            IsIndexer = true,
            ExplicitInterface = Listed,
            Parameters = new Values<CsParameter>([new CsParameter(Cs.Int, "index")]),
            Accessors = new Values<CsAccessor>(
            [
                Accessor("get", Cs.If(outside, Cs.Body(thrown)), Cs.Return(NodeFactory.Index(Cs.Id(Elements), index))),
                Accessor("set", Unsupported()),
            ]),
        };
    }

    private static CsTypeDeclaration Walker()
    {
        var at = Cs.Id(At);
        var current = NodeFactory.Index(Cs.Id(Array), at);
        var next = Arithmetic.Sum(at, Cs.Literal(1));
        var type = Cs.Document(Emitter.Version).Class(Enumerator).Modifier("file").Sealed().Generic("TElement")
            .Base(Walked)
            .Field(Cs.Array(Element), Array).Private().ReadOnly().End()
            .Field(Cs.Type("int"), Size).Private().ReadOnly().End()
            .Field(Cs.Type("int"), At).Private().End()
            .Constructor().Internal().Parameter(Cs.Array(Element), "array").Parameter(Cs.Type("int"), "count")
            .Body(
            [
                Set(Cs.Id(Array), Cs.Id("array")),
                Set(Cs.Id(Size), Cs.Id("count")),
                Set(at, Cs.Literal(-1)),
            ])
            .End()
            .Add(new CsProperty(Element, "Current")
            {
                Modifiers = new Values<string>(["public"]),
                Accessors = new Values<CsAccessor>([Accessor("get", Cs.Return(current))]),
            })
            .Add(Property(
                Cs.Nullable(Cs.Type("object")), "Current", Cs.Type(Plain + "IEnumerator"), Cs.Id("Current")))
            .Method(Cs.Type("bool"), "MoveNext").Public()
            .Body(
            [
                Cs.If(Cs.Binary(CsOperator.LessThan, next, Cs.Id(Size)), Cs.Body(
                    Set(at, next),
                    Cs.Return(Cs.Literal(true)))),
                Cs.Return(Cs.Literal(false)),
            ])
            .End()
            .Method(Cs.Type("void"), "Dispose").Public().Body([]).End()
            .Method(Cs.Type("void"), "Reset").Public().Body(Set(at, Cs.Literal(-1))).End();
        return type.End().Build().Types[0];
    }

    private static CsTypeDeclaration Table(bool joined, bool optimized, int major)
    {
        var type = Cs.Document(Emitter.Version).Class(Lookup).Modifier("file").Sealed()
            .Generic("TKey").Generic("TElement")
            .Field(Cs.Generic(Collections + "IEqualityComparer", KeyType), Comparer).Private().ReadOnly().End()
            .Field(Cs.Array(Cs.Nullable(Grouped)), Buckets).Private().End()
            .Field(Cs.Nullable(Grouped), Last).Internal().End()
            .Field(Cs.Type("int"), Count).Internal().End();
        type = Resizing(Primal(Added(Started(type), optimized), major), major);
        return (joined ? Sought(Kept(type, optimized), optimized) : type).End().Build().Types[0];
    }

    private static TypeBuilder<FileBuilder> Kept(TypeBuilder<FileBuilder> type, bool optimized)
    {
        var key = Cs.Id("key");
        var added = Cs.Id(Get).Call(key).Member(Add).Call(Cs.Id("element"));
        return type.Method(Cs.Type("void"), Keep).Internal()
            .Parameter(KeyType, "key")
            .Parameter(Element, "element")
            .Body(Cs.If(Present(optimized, key), Cs.Body(Cs.Statement(added))))
            .End();
    }

    private static CsExpression Present(bool optimized, CsExpression key) => optimized
        ? Cs.Binary(CsOperator.NotEqual, key, Cs.Literal(null))
        : Cs.Unary(CsOperator.Not, NullTest.Of(optimized, KeyType, key));

    private static TypeBuilder<FileBuilder> Sought(TypeBuilder<FileBuilder> type, bool optimized) =>
        type.Method(Cs.Nullable(Grouped), Find).Internal().Parameter(KeyType, "key")
            .Body([.. Searched(optimized), Cs.Return(Cs.Literal(null))])
            .End();

    private static CsStatement[] Searched(bool optimized)
    {
        var key = Cs.Id("key");
        var hash = Cs.Id("hash");
        var group = Cs.Id("group");
        var length = Cs.Id(Buckets).Member("Length");
        var masked = Cs.Binary(
            CsOperator.BitwiseAnd, Cs.Id(Comparer).Member("GetHashCode").Call(key), Cs.Literal(int.MaxValue));
        var hashed = NodeFactory.Conditional(NullTest.Of(optimized, KeyType, key), Cs.Literal(0), masked);
        var slot = NodeFactory.Index(Cs.Id(Buckets), Cs.Binary(
            CsOperator.Modulo, NodeFactory.Unsigned(hash), NodeFactory.Unsigned(length)));
        var same = Cs.Binary(
            CsOperator.AndAlso,
            Cs.Binary(CsOperator.Equal, group.Member(Hash), hash),
            Cs.Id(Comparer).Member("Equals").Call(group.Member(Stored), key));
        return
        [
            Cs.Local(Cs.Type("int"), "hash", hashed),
            Cs.Local(Cs.Nullable(Grouped), "group", slot),
            Cs.While(
                Cs.Binary(CsOperator.NotEqual, group, Cs.Literal(null)),
                Cs.Body(
                    Cs.If(same, Cs.Body(Cs.Return(group))),
                    Set(group, group.Member(Chain)))),
        ];
    }

    private static TypeBuilder<FileBuilder> Started(TypeBuilder<FileBuilder> type)
    {
        var given = Cs.Generic(Collections + "IEqualityComparer", KeyType);
        var standard = NodeFactory.TypeReference(Cs.Generic(Collections + "EqualityComparer", KeyType))
            .Member("Default");
        return type.Constructor().Internal().Parameter(Cs.Nullable(given), "comparer")
            .Body(
            [
                Set(Cs.Id(Comparer), Cs.Binary(CsOperator.Coalesce, Cs.Id("comparer"), standard)),
                Set(Cs.Id(Buckets), NodeFactory.NewArray(Cs.Nullable(Grouped), Cs.Literal(FirstSize))),
            ])
            .End();
    }

    private static TypeBuilder<FileBuilder> Added(TypeBuilder<FileBuilder> type, bool optimized)
    {
        var key = Cs.Id("key");
        var hash = Cs.Id("hash");
        var added = Cs.Id("added");
        var last = Cs.Id(Last);
        var count = Cs.Id(Count);
        var length = Cs.Id(Buckets).Member("Length");
        var bucket = NodeFactory.Index(Cs.Id(Buckets), Cs.Id("bucket"));
        var chained = Cs.If(
            Cs.Binary(CsOperator.Equal, last, Cs.Literal(null)),
            Cs.Body(Set(added.Member(Next), added))) with
        {
            Else = Cs.Block(
            [
                Set(added.Member(Next), NodeFactory.NullForgiving(last).Member(Next)),
                Set(NodeFactory.NullForgiving(last).Member(Next), added),
            ]),
        };
        return type.Method(Grouped, Get).Internal().Parameter(KeyType, "key")
            .Body(
            [
                .. Searched(optimized),
                Cs.If(Cs.Binary(CsOperator.Equal, count, length), Cs.Body(Cs.Statement(Cs.Id("Resize").Call()))),
                Cs.Local(Cs.Type("int"), "bucket", Cs.Binary(CsOperator.Modulo, hash, length)),
                Cs.Var("added", NodeFactory.New(Grouped, key, hash)),
                Set(added.Member(Chain), bucket),
                Set(bucket, added),
                chained,
                Set(last, added),
                Set(count, Arithmetic.Sum(count, Cs.Literal(1))),
                Cs.Return(added),
            ])
            .End();
    }

    private static TypeBuilder<FileBuilder> Primal(TypeBuilder<FileBuilder> type, int major)
    {
        if (major < PrimeMajor)
        {
            type = type.Field(Cs.Type("int"), Running).Private().Static().End();
        }

        var count = Cs.Id(Count);
        var sizes = Primes.Select((size, at) => Cs.If(
            Cs.Binary(CsOperator.LessThanOrEqual, count, Cs.Literal(at == 0 ? FirstSize : Primes[at - 1])),
            Cs.Body(Cs.Return(Cs.Literal(size)))));
        return type.Method(Cs.Type("int"), Grown).Private()
            .Body([.. sizes, Cs.Return(Cs.Literal(LargestPrime))])
            .End();
    }

    private static TypeBuilder<FileBuilder> Resizing(TypeBuilder<FileBuilder> type, int major)
    {
        var size = Cs.Id("size");
        var group = Cs.Id("group");
        var resized = Cs.Id("resized");
        var last = NodeFactory.NullForgiving(Cs.Id(Last));
        var doubled = Cs.Binary(
            CsOperator.Add, Cs.Binary(CsOperator.Multiply, Cs.Id(Count), Cs.Literal(2)), Cs.Literal(1));
        var bucket = NodeFactory.Index(resized, Cs.Id("bucket"));
        CsExpression grown = Cs.Id(Grown).Call();
        CsStatement[] asked = [];
        if (major < PrimeMajor)
        {
            // Code built for an older framework can run on a newer one. Asked once, at the first growth:
            // Environment.Version makes an object.
            var running = Cs.Id(Running);
            var unread = Cs.Binary(CsOperator.Equal, running, Cs.Literal(0));
            asked = [Cs.If(unread, Cs.Body(Set(running, ForeignList.RunningMajor)))];
            var older = Cs.Binary(CsOperator.LessThan, running, Cs.Literal(PrimeMajor));
            grown = NodeFactory.Conditional(older, NodeFactory.Checked(doubled), grown);
        }

        return type.Method(Cs.Type("void"), "Resize").Private()
            .Body(
            [
                .. asked,
                Cs.Local(Cs.Type("int"), "size", grown),
                Cs.Var("resized", NodeFactory.NewArray(Cs.Nullable(Grouped), size)),
                Cs.Local(Grouped, "group", last),
                Cs.For(
                    NodeFactory.Counter("at", Cs.Literal(0)),
                    Cs.Binary(CsOperator.LessThan, Cs.Id("at"), Cs.Id(Count)),
                    new Values<CsExpression>([Arithmetic.Next(Cs.Id("at"))]),
                    Cs.Body(
                        Set(group, NodeFactory.NullForgiving(group.Member(Next))),
                        Cs.Local(Cs.Type("int"), "bucket", Cs.Binary(CsOperator.Modulo, group.Member(Hash), size)),
                        Set(group.Member(Chain), bucket),
                        Set(bucket, group))),
                Set(Cs.Id(Buckets), resized),
            ])
            .End();
    }

    private static CsProperty Property(CsType type, string name, CsType implemented, CsExpression value) =>
        new(type, name)
        {
            ExplicitInterface = implemented,
            Accessors = new Values<CsAccessor>([Accessor("get", Cs.Return(value))]),
        };

    private static CsMethod Member(
        CsType type,
        string name,
        CsType implemented,
        CsParameter[] parameters,
        CsStatement statement) =>
        NodeFactory.ExplicitInterfaceMethod(type, name, implemented, statement) with
        {
            Parameters = new Values<CsParameter>(parameters),
        };

    private static CsAccessor Accessor(string name, params CsStatement[] body) =>
        new(name) { Body = Cs.Body(body) };

    private static CsStatement Unsupported() =>
        Cs.Throw(NodeFactory.New(Cs.Type("global::System.NotSupportedException")));

    private static CsExpression Call(string type, string method, CsType argument) =>
        (NodeFactory.TypeReference(Cs.Type(type)).Member(method) with
        {
            TypeArguments = new Values<CsType>([argument]),
        }).Call();

    private static CsExpression Call(string type, string method, params CsExpression[] arguments) =>
        NodeFactory.TypeReference(Cs.Type(type)).Member(method).Call(arguments);

    private static CsStatement Resized(CsExpression size) => Cs.Statement(
        Call(Arrays, "Resize", NodeFactory.Ref(Cs.Id(Elements)), size));

    private static CsStatement Set(CsExpression target, CsExpression value) =>
        Cs.Statement(Cs.Assign(target, value));
}
