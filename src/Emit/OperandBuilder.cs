using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A Range or Repeat call as the operand of a Concat: its checks at that call, its bounds in its own pooled carrier.
internal static class OperandBuilder
{
    private const string Prefix = "Operand";
    private const string Items = "_items";
    private const string Kept = "items";
    private const string Taken = "Taken";
    private const string Handed = "Handed";
    private const string Rented = "operand";
    private const string Held = "held";
    private const string Passed = "handed";
    private const string Count = "count";
    private const string Grown = "grown";

    // The method that stands for the call; it shares no name with the carrier class it fills.
    private const string Call = "Sourced";

    public static IEnumerable<int> Stages(ChainShape shape) =>
        Enumerable.Range(0, shape.Plan.Stages.Length).Where(shape.IsGeneratedOperand);

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape) =>
        Stages(shape).Select(stage => Declaration(shape, stage));

    public static TypeBuilder<FileBuilder> AddSiteTo(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        int site,
        int stage,
        Location location) =>
        Signature(type, shape, stage, Call + stage + "_" + site)
            .Attribute(LocationAttribute.Usage(location))
            .Attribute(SiteBuilder.Inlined())
            .Body(Cs.Return(Cs.Id(Call + stage).Call(Cs.Id(First(shape, stage)), Cs.Id(Count))))
            .End();

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        foreach (var stage in Stages(shape))
        {
            var method = Signature(type, shape, stage, Call + stage);
            if (shape.PerSite)
            {
                method = method.Attribute(LocationAttribute.Usage(shape.Plan.Stages[stage].OperandLocation!))
                    .Attribute(SiteBuilder.Inlined());
            }

            type = method.Body([.. Body(shape, stage)]).End();
        }

        return type;
    }

    // What a link stores: the bounds, the carrier back in its slot; the empty array leaves the items empty.
    public static CsExpression Stored(ChainShape shape, int stage, string argument) => NodeFactory.Conditional(
        Is(shape, stage, argument, Held),
        Cs.Id(Held).Member(Taken).Call(),
        NodeFactory.Default());

    // The whole operand behind a list, grown as AddRange grows it for the collection the operand call stands for.
    public static CsStatement Appended(ChainShape shape, int link, CsExpression list)
    {
        var operand = Cs.Id(shape.Local(link));
        return shape.IsGeneratedOperand(link)
            ? Copied(operand, Grown + link, list)
            : Cs.Statement(list.Member("AddRange").Call(operand));
    }

    // The items of a generated source are no collection: the list takes them by their length and their own copy.
    public static CsStatement Copied(CsExpression items, string before, CsExpression list)
    {
        var at = Cs.Id(before);
        var count = NodeFactory.Checked(Cs.Binary(CsOperator.Add, at, items.Member(RootItems.Length)));
        var tail = ToListNames.Marshal("AsSpan").Call(list).Member("Slice").Call(at);
        return Cs.Block(
        [
            Cs.Var(before, list.Member("Count")),
            Cs.Statement(ToListNames.Marshal("SetCount").Call(list, count)),
            Cs.Statement(items.Member(RootItems.CopyTo).Call(tail)),
        ]);
    }

    // Before a call of System.Linq: the operand it gets is the sequence the operand call would have given it.
    public static IEnumerable<CsStatement> Unwrapped(ChainShape shape, int stage, string argument) =>
        shape.IsGeneratedOperand(stage)
            ?
            [
                Cs.If(
                    Is(shape, stage, argument, Passed),
                    Cs.Body(Cs.Statement(Cs.Assign(Cs.Id(argument), Cs.Id(Passed).Member(Handed).Call())))),
            ]
            : [];

    public static CsExpression Absent(ChainShape shape, int stage, CsExpression operand) => Cs.Binary(
        CsOperator.Equal,
        NodeFactory.As(Carrier(shape, stage, shape.SignatureText(stage)), operand),
        Cs.Literal(null));

    private static CsExpression Is(ChainShape shape, int stage, string argument, string name) => NodeFactory.Is(
        Cs.Id(argument),
        Cs.DeclarationPattern(Carrier(shape, stage, shape.SignatureText(stage)), name));

    private static string Name(int stage) => Prefix + stage;

    private static bool Generic(ChainShape shape, int stage) => shape.Parameters.Contains(shape.ElementText(stage));

    private static CsType Carrier(ChainShape shape, int stage, string element) => Generic(shape, stage)
        ? Cs.Generic(Name(stage), TypeText.Parse(element))
        : Cs.Type(Name(stage));

    private static RootKind Kind(ChainShape shape, int stage) => shape.Plan.Stages[stage].OperandRoot!.Value;

    private static string Element(ChainShape shape, int stage) =>
        Kind(shape, stage) == RootKind.Range ? "int" : shape.SignatureText(stage);

    private static string First(ChainShape shape, int stage) =>
        Kind(shape, stage) == RootKind.Range ? "start" : "element";

    private static MethodBuilder<TypeBuilder<FileBuilder>> Signature(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        int stage,
        string name)
    {
        var element = TypeText.Parse(Element(shape, stage));
        var method = type.Method(Cs.Generic("IEnumerable", element), name).Public().Static()
            .Parameter(element, First(shape, stage))
            .Parameter(Cs.Int, Count);
        return Kind(shape, stage) == RootKind.Repeat && Generic(shape, stage)
            ? method.Generic(shape.SignatureText(stage))
            : method;
    }

    private static IEnumerable<CsStatement> Body(ChainShape shape, int stage)
    {
        var kind = Kind(shape, stage);
        var element = Element(shape, stage);
        var first = Cs.Id(First(shape, stage));
        var count = Cs.Id(Count);
        var carrier = Carrier(shape, stage, element);
        var qualifier = Generic(shape, stage)
            ? NodeFactory.GenericName(Name(stage), [TypeText.Parse(element)])
            : Cs.Id(Name(stage));
        // A mirrored chain keeps its operand under the switch: its links would lose a sequence they do not know.
        if (!shape.SizeOptimised.Mirrored)
        {
            yield return Cs.If(
                StandDown.On,
                Cs.Body(Cs.Return(ForeignList.Linq(kind.ToString()).Call(first, count))));
        }

        yield return RootBuilder.Rejected(kind, first);
        yield return Cs.If(
            Cs.Binary(CsOperator.Equal, count, Cs.Literal(0)),
            Cs.Body(Cs.Return(EmptyArray.Of(TypeText.Parse(element)))));
        var taken = SlotStripes.Exchange(qualifier.Member(SlotStripes.Take).Call());
        yield return Cs.Local(
            carrier,
            Rented,
            Cs.Binary(CsOperator.Coalesce, taken, NodeFactory.New(carrier)));
        var made = NodeFactory.New(
            RootItems.Type(kind, element, shape.IsGeneric), first, RootBuilder.Bound(kind, first));
        yield return Cs.Statement(Cs.Assign(Cs.Id(Rented).Member(Items), made));
        yield return Cs.Return(Cs.Id(Rented));
    }

    private static CsTypeDeclaration Declaration(ChainShape shape, int stage)
    {
        var element = TypeText.Parse(shape.ElementText(stage));
        var type = Cs.Document(Emitter.Version).Class(Name(stage)).Modifier("file").Sealed();
        type = Generic(shape, stage) ? type.Generic(shape.ElementText(stage)) : type;
        type = type.Base(Cs.Generic("IEnumerable", element));
        type = SlotStripes.AddTo(type, Carrier(shape, stage, shape.ElementText(stage)), string.Empty);
        var held = shape.HeldType(stage);
        var items = Cs.Id(Items);
        type = type.Field(held, Items).Internal().End()
            .Add(RootItems.Method(
                held,
                Taken,
                [],
                Cs.Local(held, Kept, items),
                Cs.Statement(Cs.Assign(items, NodeFactory.Default())),
                SlotStripes.Release(Cs.Id(SlotStripes.Put).Call(), NodeFactory.This()),
                Cs.Return(Cs.Id(Kept))))
            .Add(RootItems.Method(
                Cs.Generic("IEnumerable", element),
                Handed,
                [],
                Cs.Return(Cs.Id(Taken).Call().Member(RootItems.Rebuilt).Call())));
        return type
            .Add(CarrierBuilder.Enumerator(Cs.Generic("IEnumerator", element), Cs.Generic("IEnumerable", element)))
            .Add(CarrierBuilder.Enumerator(Cs.Type("IEnumerator"), Cs.Type("IEnumerable")))
            .End().Build().Types[0];
    }
}
