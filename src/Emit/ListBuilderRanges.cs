using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;
using Members = Neemle.CSharpComposer.Builders.TypeBuilder<
    Neemle.CSharpComposer.Builders.TypeBuilder<Neemle.CSharpComposer.Builders.FileBuilder>>;

namespace LinqLite.Emit;

// SegmentedArrayBuilder.AddRange call for call: what a collection is asked and what is rented are the reference's.
internal static class ListBuilderRanges
{
    private const string Source = "source";
    private const string Collection = "collection";
    private const string Total = "total";
    private const string Room = "room";
    private const string Span = "span";
    private const string First = "first";
    private const string Required = "required";
    private const string Each = "each";
    private const string Held = "heldItem";
    private const string AddSpan = "AddSpan";
    private const string Expand = "Expand";
    private const int MinimumRent = 16;

    public static Members AddTo(Members type, CsType item) => Expanded(Spanned(Ranged(type, item), item), item);

    private static CsExpression Current => ListBuilderNames.This(ListBuilderNames.Current);

    private static CsExpression Used => ListBuilderNames.This(ListBuilderNames.Used);

    private static CsExpression Count => ListBuilderNames.This(ListBuilderNames.Count);

    private static CsExpression Remaining => Arithmetic.Difference(Current.Member("Length"), Used);

    private static CsStatement Set(CsExpression target, CsExpression value) => Cs.Statement(Cs.Assign(target, value));

    private static Members Ranged(Members type, CsType item)
    {
        var source = Cs.Id(Source);
        var collection = Cs.Id(Collection);
        var total = Cs.Id(Total);
        var sequence = Cs.Generic("global::System.Collections.Generic.IEnumerable", item);
        var counted = Cs.Generic("global::System.Collections.Generic.ICollection", item);
        var list = Cs.Generic("global::System.Collections.Generic.List", item);
        CsStatement Spanning(CsType exact, CsExpression read) => Cs.If(
            Cs.Binary(CsOperator.Equal, source.Member("GetType").Call(), NodeFactory.TypeOf(exact)),
            Cs.Body(Cs.Statement(Cs.Id(AddSpan).Call(read)), Cs.Return()));
        CsExpression Read(CsType exact) =>
            NodeFactory.Generic("global::System.Runtime.CompilerServices.Unsafe", "As", exact).Call(source);
        var array = Cs.Array(item, 1);
        return type.Method(Cs.Type("void"), SelectManyTerminal.AddRange).Public()
            .Parameter(sequence, Source, null, null)
            .Body(
                Cs.Var(Collection, NodeFactory.As(counted, source)),
                Cs.If(
                    Cs.Binary(CsOperator.NotEqual, collection, Cs.Literal(null)),
                    Cs.Body(
                        NodeFactory.Int(Total, collection.Member("Count")),
                        Cs.If(Cs.Binary(CsOperator.Equal, total, Cs.Literal(0)), Cs.Body(Cs.Return())),
                        Spanning(array, Read(array)),
                        Spanning(list, ToListNames.Marshal("AsSpan").Call(Read(list))),
                        Copied(collection, total))),
                TypeSpelling.ForEach(
                    item,
                    Each,
                    source,
                    Cs.Body(
                        Cs.Local(item, Held, Cs.Id(Each)),
                        BuilderCalls.Add(NodeFactory.This(), Cs.Id(Held)))))
            .End();
    }

    // A collection is copied whole only where no hole is left: otherwise, and over an unused scratch, it is walked.
    private static CsStatement Copied(CsExpression collection, CsExpression total)
    {
        var room = Cs.Id(Room);
        var segment = NodeFactory.Index(
            ListBuilderNames.This(ListBuilderNames.Held), Arithmetic.Difference(Count, Cs.Literal(1)));
        var grown = Cs.Binary(
            CsOperator.OrElse,
            Cs.Binary(CsOperator.NotEqual, Count, Cs.Literal(0)),
            Cs.Binary(CsOperator.GreaterThanOrEqual, Used, Current.Member("Length")));
        return Cs.If(
            grown,
            Cs.Body(
                NodeFactory.Int(Room, Remaining),
                Cs.If(
                    Cs.Binary(CsOperator.Equal, room, Cs.Literal(0)),
                    Cs.Body(
                        Cs.Statement(Cs.Id(Expand).Call(total)),
                        Cs.Statement(collection.Member("CopyTo").Call(segment, Cs.Literal(0))),
                        Set(Used, total),
                        Cs.Return())),
                Cs.If(
                    Cs.Binary(CsOperator.LessThanOrEqual, total, room),
                    Cs.Body(
                        Cs.Statement(collection.Member("CopyTo").Call(segment, Used)),
                        Set(Used, Arithmetic.Sum(Used, total)),
                        Cs.Return()))));
    }

    private static Members Spanned(Members type, CsType item)
    {
        var span = Cs.Id(Span);
        var first = Cs.Id(First);
        var smaller = ListBuilderNames.System("Math").Member("Min").Call(Remaining, span.Member("Length"));
        var taken = span.Member("Slice").Call(Cs.Literal(0), first).Member("CopyTo")
            .Call(Current.Member("Slice").Call(Used));
        return type.Method(Cs.Type("void"), AddSpan).Private()
            .Parameter(Cs.Generic("global::System.ReadOnlySpan", item), Span, null, null)
            .Body(
                NodeFactory.Int(First, smaller),
                Cs.Statement(taken),
                Set(Used, Arithmetic.Sum(Used, first)),
                Set(span, span.Member("Slice").Call(first)),
                Cs.If(
                    Cs.Unary(CsOperator.Not, span.Member("IsEmpty")),
                    Cs.Body(
                        Cs.Statement(Cs.Id(Expand).Call(span.Member("Length"))),
                        Cs.Statement(span.Member("CopyTo").Call(Current)),
                        Set(Used, span.Member("Length")))))
            .End();
    }

    // A new segment, twice the current one or what is asked for, and nothing written in it: the caller fills it.
    private static Members Expanded(Members type, CsType item)
    {
        var required = Cs.Id(Required);
        var length = Cs.Id("length");
        var full = Cs.Id("full");
        var segment = Cs.Id("segment");
        var math = ListBuilderNames.System("Math");
        var most = ListBuilderNames.System("Array").Member("MaxLength");
        var past = Cs.Binary(CsOperator.GreaterThan, full, most);
        var exhausted = Cs.Throw(NodeFactory.New(Cs.Type("global::System.OutOfMemoryException")));
        var wanted = math.Member("Max").Call(
            math.Member("Max").Call(required, Cs.Literal(MinimumRent)),
            Arithmetic.Product(Arithmetic.Converted("long", length), Cs.Literal(2)));
        var size = Arithmetic.Converted("int", math.Member("Min").Call(wanted, Arithmetic.Converted("long", most)));
        return type.Method(Cs.Type("void"), Expand).Private()
            .Parameter(Cs.Type("int"), Required, null, null)
            .Body(
                NodeFactory.Int("length", Current.Member("Length")),
                NodeFactory.Int("full", Arithmetic.Sum(ListBuilderNames.This(ListBuilderNames.Full), length)),
                Cs.If(past, Cs.Body(exhausted)),
                Cs.Local(Cs.Array(item, 1), "segment", ListBuilderNames.Pool.Member("Rent").Call(size)),
                Set(NodeFactory.Index(ListBuilderNames.This(ListBuilderNames.Held), Count), segment),
                Set(Count, Arithmetic.Sum(Count, Cs.Literal(1))),
                Set(ListBuilderNames.This(ListBuilderNames.Full), full),
                Set(Current, segment))
            .End();
    }
}
