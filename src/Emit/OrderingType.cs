using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// What a sort keeps between the calls of a chain: the arrays, its delegates and the methods of System.Linq's sorter.
internal static class OrderingType
{
    public const string Name = "Ordering";

    public const string Items = "items";

    public const string Map = "map";

    public const string Plain = "Plain";

    public const string Packed = "packed";

    public const string Mask = "Mask";

    public const string Take = "Take";

    public const string Room = "Room";

    public const string Return = "Return";

    public const string Sorting = "Sorting";

    public const string Selected = "Selected";

    public const string Smallest = "Smallest";

    public const string Partial = "Partial";

    private const string Compare = "Compare";

    private const string CompareDefault = "CompareDefault";

    private const string Spare = "s_spare";

    private const string Sorter = "sorter";

    private const string Used = "used";

    private const string Kept = "kept";

    private const string Held = "held";

    private const int RetainBytes = 65536;

    private static readonly CsType Element = Cs.TypeParameter("TElement");

    private static readonly CsType Int = Cs.Type("int");

    public static string Keys(int level) => "keys" + level;

    public static string Comparer(int level) => "comparer" + level;

    public static bool Holds(OrderedLevel level) => level.IsText || level.Given is not null;

    // The local of the comparer a level reads with: the one given, or the default where null was given.
    public static string By(int level) => "by" + level;

    public static CsType ComparerOf(CsType key) => Cs.Generic("global::System.Collections.Generic.IComparer", key);

    public static CsExpression Default(CsType key) => NodeFactory
        .TypeReference(Cs.Generic("global::System.Collections.Generic.Comparer", key))
        .Member("Default");

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape) =>
        OrderedPlan.Of(shape) is { } plan ? [Build(plan)] : [];

    private static CsTypeDeclaration Build(OrderedPlan plan)
    {
        var type = Cs.Document(Emitter.Version).Class(Name).Modifier("file").Sealed();
        type = Fields(type, plan);
        type = Returning(Rooming(Taking(Plainness(type, plan.Element))), plan);
        type = plan.Packed ? Masked(type, plan.Levels[0]) : type;
        type = Sorters(Comparing(type, plan), plan);
        type = Selecting(Ties(type));
        type = plan.IsWindowed ? Partially(Least(type)) : type;
        return type.End().Build().Types[0];
    }

    private static TypeBuilder<FileBuilder> Fields(TypeBuilder<FileBuilder> type, OrderedPlan plan)
    {
        type = type.Field(Cs.Nullable(Cs.Type(Name)), Spare).Private().Static()
            .Attribute(Cs.Attribute(Cs.Type("global::System.ThreadStaticAttribute"))).End()
            .Field(Cs.Nullable(Cs.Array(plan.Element)), Items).Internal().End()
            .Field(Cs.Nullable(Cs.Array(Int)), Map).Internal().End()
            .Field(Cs.Nullable(Comparison), "general").Private().End();
        type = plan.Levels.Count == 1
            ? type.Field(Cs.Nullable(Comparison), "primitive").Private().End()
            : type;
        type = plan.Packed
            ? type.Field(Cs.Nullable(Cs.Array(Cs.Type("ulong"))), Packed).Internal().End()
            : type;
        for (var at = 0; at < plan.Levels.Count; at++)
        {
            var level = plan.Levels[at];
            type = type.Field(Cs.Nullable(Cs.Array(level.Type)), Keys(at)).Internal().End();
            type = Holds(level)
                ? type.Field(Cs.Nullable(ComparerOf(level.Type)), Comparer(at)).Internal().End()
                : type;
        }

        return type;
    }

    private static CsType Comparison => Cs.Generic("global::System.Comparison", Int);

    private static TypeBuilder<FileBuilder> Plainness(TypeBuilder<FileBuilder> type, CsType element)
    {
        var code = Cs.Id("code");
        var typeCode = NodeFactory.TypeReference(Cs.Type("global::System.TypeCode"));
        var integral = Cs.Binary(
            CsOperator.AndAlso,
            Cs.Binary(CsOperator.GreaterThanOrEqual, code, typeCode.Member("Boolean")),
            Cs.Binary(CsOperator.LessThanOrEqual, code, typeCode.Member("UInt64")));
        var plain = new[] { "Int128", "UInt128", "IntPtr", "UIntPtr" }
            .Select(name => "global::System." + name)
            .Select(name => Cs.Binary(
                CsOperator.Equal, NodeFactory.TypeOf(Element), NodeFactory.TypeOf(Cs.Type(name))))
            .Aggregate(integral, (any, one) => Cs.Binary(CsOperator.OrElse, any, one));
        // A type argument may carry the '?' of a reference, which typeof of the type itself does not take.
        return type.Method(Cs.Type("bool"), "IsPlain").Private().Static().Generic("TElement")
            .Body(
                Cs.Var(
                    "code",
                    NodeFactory.TypeReference(Cs.Type("global::System.Type")).Member("GetTypeCode")
                        .Call(NodeFactory.TypeOf(Element))),
                Cs.Return(plain))
            .End()
            .Property(Cs.Type("bool"), Plain).Internal().Static().Get()
            .Initialize(NodeFactory.GenericName("IsPlain", [element]).Call()).End();
    }

    // What a key's bits are turned over by, so that they order as the key does: the sign bit of a signed key, and
    // every bit for a descending order.
    private static TypeBuilder<FileBuilder> Masked(TypeBuilder<FileBuilder> type, OrderedLevel level)
    {
        var word = Cs.Type("uint");
        var code = Cs.Id("code");
        var typeCode = NodeFactory.TypeReference(Cs.Type("global::System.TypeCode"));
        var signed = new[] { "SByte", "Int16", "Int32" }
            .Select(name => (CsExpression)Cs.Binary(CsOperator.Equal, code, typeCode.Member(name)))
            .Aggregate((any, one) => Cs.Binary(CsOperator.OrElse, any, one));
        var sign = NodeFactory.Conditional(
            signed,
            Cs.Binary(CsOperator.LeftShift, NodeFactory.Cast(word, Cs.Literal(1)), Cs.Literal(level.Bits - 1)),
            NodeFactory.Cast(word, Cs.Literal(0)));
        CsExpression turned = level.Descending
            ? Cs.Binary(CsOperator.ExclusiveOr, NodeFactory.TypeReference(word).Member("MaxValue"), Cs.Id("sign"))
            : Cs.Id("sign");
        return type.Method(word, "MaskOf").Private().Static().Generic("TElement")
            .Body(
                Cs.Var(
                    "code",
                    NodeFactory.TypeReference(Cs.Type("global::System.Type")).Member("GetTypeCode")
                        .Call(NodeFactory.TypeOf(Element))),
                Cs.Var("sign", sign),
                Cs.Return(turned))
            .End()
            .Property(word, Mask).Internal().Static().Get()
            .Initialize(NodeFactory.GenericName("MaskOf", [level.Type]).Call()).End();
    }

    private static TypeBuilder<FileBuilder> Taking(TypeBuilder<FileBuilder> type)
    {
        var spare = Cs.Id("spare");
        return type.Method(Cs.Type(Name), Take).Internal().Static()
            .Body(
                Cs.Var("spare", Cs.Id(Spare)),
                Cs.Statement(Cs.Assign(Cs.Id(Spare), Cs.Literal(null))),
                Cs.Return(Cs.Binary(CsOperator.Coalesce, spare, NodeFactory.New(Cs.Type(Name)))))
            .End();
    }

    private static TypeBuilder<FileBuilder> Rooming(TypeBuilder<FileBuilder> type)
    {
        var array = Cs.Array(Element);
        var held = Cs.Id(Held);
        var length = Cs.Id("length");
        var small = Cs.Binary(
            CsOperator.OrElse,
            Cs.Binary(CsOperator.Equal, held, Cs.Literal(null)),
            Cs.Binary(CsOperator.LessThan, held.Member("Length"), length));
        return type.Method(array, Room).Internal().Static().Generic("TElement")
            .Parameter(Cs.Nullable(array), Kept, "ref").Parameter(Int, "length")
            .Body(
                Cs.If(
                    Cs.Binary(CsOperator.Equal, length, Cs.Literal(0)),
                    Cs.Body(Cs.Return(EmptyArray.Of(Element)))),
                Cs.Local(Cs.Nullable(array), Held, Cs.Id(Kept)),
                Cs.If(small, Cs.Body(
                    Cs.Statement(Cs.Assign(held, NodeFactory.NewArray(Element, length))),
                    Cs.Statement(Cs.Assign(Cs.Id(Kept), held)))),
                Cs.Return(NodeFactory.NullForgiving(held)))
            .End();
    }

    private static TypeBuilder<FileBuilder> Returning(TypeBuilder<FileBuilder> type, OrderedPlan plan)
    {
        var sorter = Cs.Id(Sorter);
        var released = new List<CsStatement> { Dropped(sorter.Member(Items)), Dropped(sorter.Member(Map)) };
        if (plan.Packed)
        {
            released.Add(Dropped(sorter.Member(Packed)));
        }
        for (var at = 0; at < plan.Levels.Count; at++)
        {
            var keys = sorter.Member(Keys(at));
            released.Add(plan.Levels[at].Identity
                ? Cs.Statement(Cs.Assign(keys, Cs.Literal(null)))
                : Dropped(keys));
            if (Holds(plan.Levels[at]))
            {
                released.Add(Cs.Statement(Cs.Assign(sorter.Member(Comparer(at)), Cs.Literal(null))));
            }
        }

        released.Add(Cs.Statement(Cs.Assign(Cs.Id(Spare), sorter)));
        return Dropping(type).Method(Cs.Type("void"), Return).Internal().Static()
            .Parameter(Cs.Type(Name), Sorter).Parameter(Int, Used)
            .Body([.. released])
            .End();
    }

    private static CsStatement Dropped(CsExpression field) =>
        Cs.Statement(Cs.Id("Drop").Call(NodeFactory.Ref(field), Cs.Id(Used)));

    private static TypeBuilder<FileBuilder> Dropping(TypeBuilder<FileBuilder> type)
    {
        var array = Cs.Array(Element);
        var held = Cs.Id(Held);
        var references = NodeFactory
            .TypeReference(Cs.Type("global::System.Runtime.CompilerServices.RuntimeHelpers"))
            .Member("IsReferenceOrContainsReferences") with
        { TypeArguments = new Values<CsType>([Element]) };
        var size = NodeFactory.TypeReference(Cs.Type("global::System.Runtime.CompilerServices.Unsafe"))
            .Member("SizeOf") with
        { TypeArguments = new Values<CsType>([Element]) };
        var bytes = Cs.Binary(
            CsOperator.Multiply, NodeFactory.Cast(Cs.Type("long"), held.Member("Length")), size.Call());
        var written = NodeFactory.TypeReference(Cs.Type("global::System.Math")).Member("Min")
            .Call(Cs.Id(Used), held.Member("Length"));
        var clear = NodeFactory.TypeReference(Cs.Type("global::System.Array")).Member("Clear")
            .Call(held, Cs.Literal(0), written);
        return type.Method(Cs.Type("void"), "Drop").Private().Static().Generic("TElement")
            .Parameter(Cs.Nullable(array), Kept, "ref").Parameter(Int, Used)
            .Body(
                Cs.Local(Cs.Nullable(array), Held, Cs.Id(Kept)),
                Cs.If(Cs.Binary(CsOperator.Equal, held, Cs.Literal(null)), Cs.Body(Cs.Return())),
                Cs.If(references.Call(), Cs.Body(Cs.Statement(clear))),
                Cs.If(
                    Cs.Binary(CsOperator.GreaterThan, bytes, Cs.Literal(RetainBytes)),
                    Cs.Body(Cs.Statement(Cs.Assign(Cs.Id(Kept), Cs.Literal(null))))))
            .End();
    }

    // CompareAnyKeys of the sorter chain: the first key that tells, else the earlier element first.
    private static TypeBuilder<FileBuilder> Comparing(TypeBuilder<FileBuilder> type, OrderedPlan plan)
    {
        var order = Cs.Id("order");
        var body = new List<CsStatement>();
        for (var at = 0; at < plan.Levels.Count; at++)
        {
            var level = plan.Levels[at];
            var compared = Compared(level, at, Cs.Id("first"), Cs.Id("second"));
            body.Add(at == 0 ? Cs.Var("order", compared) : Cs.Statement(Cs.Assign(order, compared)));
            var told = NodeFactory.Conditional(
                Cs.Binary(CsOperator.GreaterThan, order, Cs.Literal(0)),
                Cs.Literal(level.Descending ? -1 : 1),
                Cs.Literal(level.Descending ? 1 : -1));
            body.Add(Cs.If(Cs.Binary(CsOperator.NotEqual, order, Cs.Literal(0)), Cs.Body(Cs.Return(told))));
        }

        body.Add(Cs.Return(Arithmetic.Difference(Cs.Id("first"), Cs.Id("second"))));
        type = Pair(type, Compare, [.. body]);
        return plan.Levels.Count == 1 ? Pair(type, CompareDefault, [.. ByDefault(plan.Levels[0])]) : type;
    }

    // For a value key under the default comparer System.Linq's sort compares the other way round when descending.
    private static IEnumerable<CsStatement> ByDefault(OrderedLevel level)
    {
        var order = Cs.Id("order");
        var first = Cs.Id(level.Descending ? "second" : "first");
        var second = Cs.Id(level.Descending ? "first" : "second");
        var keys = NodeFactory.NullForgiving(NodeFactory.This().Member(Keys(0)));
        yield return Cs.Var("order", Default(level.Type).Member("Compare").Call(
            NodeFactory.Index(keys, first), NodeFactory.Index(keys, second)));
        yield return Cs.Return(NodeFactory.Conditional(
            Cs.Binary(CsOperator.Equal, order, Cs.Literal(0)),
            Arithmetic.Difference(Cs.Id("first"), Cs.Id("second")),
            order));
    }

    private static CsExpression Compared(OrderedLevel level, int at, CsExpression first, CsExpression second)
    {
        var keys = NodeFactory.NullForgiving(NodeFactory.This().Member(Keys(at)));
        var comparer = Holds(level)
            ? NodeFactory.NullForgiving(NodeFactory.This().Member(Comparer(at)))
            : Default(level.Type);
        return comparer.Member("Compare").Call(NodeFactory.Index(keys, first), NodeFactory.Index(keys, second));
    }

    private static TypeBuilder<FileBuilder> Pair(
        TypeBuilder<FileBuilder> type,
        string name,
        CsStatement[] body) =>
        type.Method(Int, name).Private().Parameter(Int, "first").Parameter(Int, "second").Body(body).End();

    private static TypeBuilder<FileBuilder> Sorters(TypeBuilder<FileBuilder> type, OrderedPlan plan)
    {
        var body = new List<CsStatement>();
        if (plan.Levels.Count == 1)
        {
            var level = plan.Levels[0];
            CsExpression value = NodeFactory.GenericName("IsValue", [level.Type]).Call();
            // System.Linq compares the other way round only for the default comparer itself.
            value = level.Given is null ? value : Cs.Binary(CsOperator.AndAlso, value, IsDefault(level));
            body.Add(Cs.If(value, Cs.Body([.. Made("primitive", CompareDefault)])));
            type = type.Method(Cs.Type("bool"), "IsValue").Private().Static().Generic("TElement")
                .Body(Cs.Return(NodeFactory.TypeOf(Element).Member("IsValueType")))
                .End();
        }

        body.AddRange(Made("general", Compare));
        return type.Method(Comparison, Sorting).Internal().Body([.. body]).End();
    }

    private static CsExpression IsDefault(OrderedLevel level) => NodeFactory.TypeReference(Cs.Type("object"))
        .Member("ReferenceEquals")
        .Call(NodeFactory.This().Member(Comparer(0)), Default(level.Type));

    // The delegate of a comparison, made once for a sorter.
    private static IEnumerable<CsStatement> Made(string field, string method)
    {
        var held = NodeFactory.This().Member(field);
        var none = Cs.Binary(CsOperator.Equal, held, Cs.Literal(null));
        yield return Cs.If(none, Cs.Body(Cs.Statement(Cs.Assign(held, NodeFactory.This().Member(method)))));
        yield return Cs.Return(held);
    }

    // CompareKeys of System.Linq's sorter and, below, its QuickSelect, comparison for comparison.
    private static TypeBuilder<FileBuilder> Ties(TypeBuilder<FileBuilder> type)
    {
        var first = Cs.Id("first");
        var second = Cs.Id("second");
        return Pair(type, "Against",
        [
            Cs.Return(NodeFactory.Conditional(
                Cs.Binary(CsOperator.Equal, first, second),
                Cs.Literal(0),
                Cs.Id(Compare).Call(first, second))),
        ]);
    }

    private static TypeBuilder<FileBuilder> Selecting(TypeBuilder<FileBuilder> type)
    {
        var left = Cs.Id("left");
        var right = Cs.Id("right");
        var index = Cs.Id("index");
        var i = Cs.Id("i");
        var j = Cs.Id("j");
        var after = Cs.Statement(Cs.Assign(left, Arithmetic.Sum(i, Cs.Literal(1))));
        var before = Cs.Statement(Cs.Assign(right, Arithmetic.Difference(j, Cs.Literal(1))));
        var narrowed = Cs.If(
            Lower(left, right, i, j),
            Cs.Body(
                Cs.If(Less(left, j), Cs.Body(Cs.Statement(Cs.Assign(right, j)))),
                Cs.Statement(Cs.Assign(left, i))),
            Cs.Block(
            [
                Cs.If(Less(i, right), Cs.Body(Cs.Statement(Cs.Assign(left, i)))),
                Cs.Statement(Cs.Assign(right, j)),
            ]));
        CsStatement[] pass =
        [
            .. Partitioned(),
            Cs.If(Cs.Binary(CsOperator.LessThanOrEqual, i, index), Cs.Body(after), before),
            narrowed,
        ];
        return type.Method(Int, Selected).Internal().Parameter(Int, "right").Parameter(Int, "index")
            .Body(
                Cs.Var(Map, NodeFactory.NullForgiving(NodeFactory.This().Member(Map))),
                NodeFactory.Int("length", Arithmetic.Sum(right, Cs.Literal(1))),
                NodeFactory.Int("left", Cs.Literal(0)),
                Cs.DoWhile(Cs.Body(pass), Less(left, right)),
                Cs.Return(NodeFactory.Index(Cs.Id(Map), index)))
            .End();
    }

    private static TypeBuilder<FileBuilder> Least(TypeBuilder<FileBuilder> type)
    {
        var map = Cs.Id(Map);
        var at = Cs.Id("at");
        var least = Cs.Id("least");
        var smaller = Cs.Binary(
            CsOperator.LessThan,
            Cs.Id("Against").Call(NodeFactory.Index(map, at), NodeFactory.Index(map, least)),
            Cs.Literal(0));
        return type.Method(Int, Smallest).Internal().Parameter(Int, "count")
            .Body(
                Cs.Var(Map, NodeFactory.NullForgiving(NodeFactory.This().Member(Map))),
                Cs.Var("least", Cs.Literal(0)),
                OrderedSource.Ranged(
                    "at",
                    Cs.Literal(1),
                    Cs.Id("count"),
                    [Cs.If(smaller, Cs.Body(Cs.Statement(Cs.Assign(least, at))))]),
                Cs.Return(NodeFactory.Index(map, least)))
            .End();
    }

    private static TypeBuilder<FileBuilder> Partially(TypeBuilder<FileBuilder> type)
    {
        var left = Cs.Id("left");
        var right = Cs.Id("right");
        var low = Cs.Id("low");
        var high = Cs.Id("high");
        var i = Cs.Id("i");
        var j = Cs.Id("j");
        CsStatement Sorted(CsExpression from, CsExpression to) =>
            Cs.Statement(Cs.Id(Partial).Call(from, to, low, high, Cs.Id("length")));
        var outside = Cs.If(
            Cs.Binary(CsOperator.GreaterThanOrEqual, low, i),
            Cs.Body(Cs.Statement(Cs.Assign(left, Arithmetic.Sum(i, Cs.Literal(1))))),
            Cs.If(
                Cs.Binary(CsOperator.LessThanOrEqual, high, j),
                Cs.Body(Cs.Statement(Cs.Assign(right, Arithmetic.Difference(j, Cs.Literal(1)))))));
        var narrowed = Cs.If(
            Lower(left, right, i, j),
            Cs.Body(
                Cs.If(Less(left, j), Cs.Body(Sorted(left, j))),
                Cs.Statement(Cs.Assign(left, i))),
            Cs.Block(
            [
                Cs.If(Less(i, right), Cs.Body(Sorted(i, right))),
                Cs.Statement(Cs.Assign(right, j)),
            ]));
        CsStatement[] pass = [.. Partitioned(), outside, narrowed];
        return type.Method(Cs.Type("void"), Partial).Internal()
            .Parameter(Int, "left").Parameter(Int, "right").Parameter(Int, "low").Parameter(Int, "high")
            .Parameter(Int, "length")
            .Body(
                Cs.Var(Map, NodeFactory.NullForgiving(NodeFactory.This().Member(Map))),
                Cs.DoWhile(Cs.Body(pass), Less(left, right)))
            .End();
    }

    private static CsExpression Less(CsExpression left, CsExpression right) =>
        Cs.Binary(CsOperator.LessThan, left, right);

    private static CsExpression Lower(CsExpression left, CsExpression right, CsExpression i, CsExpression j) =>
        Cs.Binary(CsOperator.LessThanOrEqual, Arithmetic.Difference(j, left), Arithmetic.Difference(right, i));

    private static IEnumerable<CsStatement> Partitioned()
    {
        var i = Cs.Id("i");
        var j = Cs.Id("j");
        var map = Cs.Id(Map);
        var pivot = Cs.Id("pivot");
        var swapped = Cs.Id("swapped");
        var half = Cs.Binary(CsOperator.RightShift, Arithmetic.Difference(j, i), Cs.Literal(1));
        yield return NodeFactory.Int("i", Cs.Id("left"));
        yield return NodeFactory.Int("j", Cs.Id("right"));
        yield return NodeFactory.Int("half", half);
        yield return Cs.Var("pivot", NodeFactory.Index(map, Arithmetic.Sum(i, Cs.Id("half"))));
        var atI = NodeFactory.Index(map, i);
        var atJ = NodeFactory.Index(map, j);
        var up = Cs.Binary(
            CsOperator.AndAlso,
            Less(i, Cs.Id("length")),
            Cs.Binary(CsOperator.GreaterThan, Cs.Id("Against").Call(pivot, atI), Cs.Literal(0)));
        var down = Cs.Binary(
            CsOperator.AndAlso,
            Cs.Binary(CsOperator.GreaterThanOrEqual, j, Cs.Literal(0)),
            Less(Cs.Id("Against").Call(pivot, atJ), Cs.Literal(0)));
        var swap = Cs.If(
            Less(i, j),
            Cs.Body(
                Cs.Var("swapped", atI),
                Cs.Statement(Cs.Assign(atI, atJ)),
                Cs.Statement(Cs.Assign(atJ, swapped))));
        yield return Cs.DoWhile(
            Cs.Body(
                Cs.While(up, Cs.Body(Cs.Statement(Arithmetic.Next(i)))),
                Cs.While(down, Cs.Body(Cs.Statement(Arithmetic.Previous(j)))),
                Cs.If(Cs.Binary(CsOperator.GreaterThan, i, j), Cs.Body(Cs.Break())),
                swap,
                Cs.Statement(Arithmetic.Next(i)),
                Cs.Statement(Arithmetic.Previous(j))),
            Cs.Binary(CsOperator.LessThanOrEqual, i, j));
    }
}
