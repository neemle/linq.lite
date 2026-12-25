using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;
using Members = Neemle.CSharpComposer.Builders.TypeBuilder<
    Neemle.CSharpComposer.Builders.TypeBuilder<Neemle.CSharpComposer.Builders.FileBuilder>>;

namespace LinqLite.Emit;

// Over a wrapper skipped Skips may leave more behind the buffer: a second body; Reverse fills it itself.
internal static class ListBuilderType
{
    private static readonly Dictionary<TerminalKind, Func<Members, CsType, Members>> Finishes = new()
    {
        { TerminalKind.ToList, ListBuilderMembers.ToList },
        { TerminalKind.ToArray, ListBuilderMembers.ToArray },
    };

    private static readonly Dictionary<TerminalKind, Func<Members, CsType, Members>> WithRoom = new()
    {
        { TerminalKind.ToList, ListBuilderMembers.ToListWithRoom },
        { TerminalKind.ToArray, ListBuilderMembers.ToArrayWithRoom },
    };

    public static bool Uses(ChainShape shape) => shape.Segmented
        ? Wrapping.Buffers(shape)
        : Finishes.ContainsKey(shape.Plan.Terminal.Kind)
            && (shape.Uniform || Bodies(shape).SelectMany(EmptyOperand.Arms).Any(plan =>
                BufferedCollection.Needed(plan) && plan.Emission != TerminalEmission.GrownToList));

    private static IEnumerable<ChainShape> Bodies(ChainShape shape) => shape.SortsAtRunTime
        ? [.. shape.Plans, shape.Sorted(RootKind.Array), shape.Sorted(RootKind.List)]
        : shape.Plans;

    private static bool UsedCompact(ChainShape shape) => shape.SizeOptimised.Terminal is { } compact
        && compact.Choices!.Forms.Any(form => compact.In(form).Emission == TerminalEmission.FusedToArray);

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape chain)
    {
        if (ReversedRoot.Applies(chain))
        {
            yield break;
        }

        var shape = Filling(chain);
        var ordered = OrderedPlan.Of(shape);
        if (!Declared(shape, ordered))
        {
            yield break;
        }

        var container = Cs.Document(Emitter.Version).Class(ListBuilderNames.Container).Modifier("file").Static();
        var item = ListBuilderNames.Item;
        var segment = Cs.Array(item, 1);
        container = InlineStruct(container, ListBuilderNames.Scratch, ListBuilderNames.ScratchLength, item);
        container = InlineStruct(container, ListBuilderNames.Segments, ListBuilderNames.SegmentsLength, segment);
        if (ordered is not null)
        {
            yield return Builder(container, Ordered(ordered), false).End().Build().Types[0];
            yield break;
        }

        var gathers = SelectManyTerminal.Gathers(shape);
        yield return Builder(container, Finished(shape), shape.Segmented, gathers).End().Build().Types[0];
    }

    public static CsTypeDeclaration Arrays() => Gathering(ListBuilderMembers.ToArray);

    public static CsTypeDeclaration Lists() => Gathering(ListBuilderMembers.ToList);

    // The builder a sink of the new core gathers in, with its one finish.
    private static CsTypeDeclaration Gathering(Func<Members, CsType, Members> finish)
    {
        var container = Cs.Document(Emitter.Version).Class(ListBuilderNames.Container).Modifier("file").Static();
        var item = ListBuilderNames.Item;
        container = InlineStruct(container, ListBuilderNames.Scratch, ListBuilderNames.ScratchLength, item);
        container = InlineStruct(
            container, ListBuilderNames.Segments, ListBuilderNames.SegmentsLength, Cs.Array(item, 1));
        return Builder(container, [finish], false).End().Build().Types[0];
    }

    private static ChainShape Filling(ChainShape shape) =>
        shape.State?.Kind == UnitKind.ReversedSequence ? ComposedTerminal.Source(shape) ?? shape : shape;

    private static Func<Members, CsType, Members>[] Finished(ChainShape shape)
    {
        var kind = shape.Plan.Terminal.Kind;
        var behind = BufferedCollection.CopiesItsOperand(shape)
            || (shape.AsksParts && (WrappedToArray.CountsFirst(shape) || WrappedToList.Tail(shape).Count > 0));
        return shape.SkipsAWrapper ? [Finishes[kind], WithRoom[kind]]
            : !behind ? [Finishes[kind]]
            : UsedCompact(shape) || !shape.Uniform ? [Finishes[kind], WithRoom[kind]]
            : [WithRoom[kind]];
    }

    private static bool Declared(ChainShape shape, OrderedPlan? ordered) =>
        Uses(shape) || UsedCompact(shape) || ordered is { FiltersBefore: true } or { FiltersBehind: true };

    private static Func<Members, CsType, Members>[] Ordered(OrderedPlan plan) =>
        plan.Shape.Plan.Terminal.Kind == TerminalKind.ToList
            ? [ListBuilderMembers.ToList, ListBuilderMembers.ToArray]
            : [ListBuilderMembers.ToArray];

    private static TypeBuilder<FileBuilder> InlineStruct(
        TypeBuilder<FileBuilder> container,
        string name,
        int length,
        CsType element) =>
        container.Struct(name).Public().Generic(ListBuilderNames.Element)
            .Attribute(ListBuilderNames.InlineArray(length))
            .Field(element, "_element").Private().End()
            .End();

    private static TypeBuilder<FileBuilder> Builder(
        TypeBuilder<FileBuilder> container,
        Func<Members, CsType, Members>[] finishes,
        bool parted,
        bool gathers = false)
    {
        var item = ListBuilderNames.Item;
        var span = ListBuilderNames.SpanOf(item);
        var spans = ListBuilderNames.SpanOf(Cs.Array(item, 1));
        var type = container.Struct(ListBuilderNames.Builder).Public().Ref()
            .Generic(ListBuilderNames.Element)
            .Field(span, ListBuilderNames.First).Private().End()
            .Field(span, ListBuilderNames.Current).Private().End()
            .Field(spans, ListBuilderNames.Held).Private().End()
            .Field(Cs.Type("int"), ListBuilderNames.Used).Private().End()
            .Field(Cs.Type("int"), ListBuilderNames.Full).Private().End()
            .Field(Cs.Type("int"), ListBuilderNames.Count).Private().End();
        type = ListBuilderMembers.Constructor(type, span, spans);
        type = ListBuilderMembers.Rented(type, Cs.Generic(ListBuilderNames.Segments, item), spans);
        type = ListBuilderMembers.Add(type, item);
        type = ListBuilderMembers.Grow(type, item);
        type = gathers ? ListBuilderRanges.AddTo(type, item) : type;
        type = finishes.Aggregate(type, (members, finish) => finish(members, item));
        type = ListBuilderMembers.CopyTo(type, item, parted);
        type = parted ? ListBuilderMembers.Size(type) : type;
        return ListBuilderMembers.Dispose(type).End();
    }
}
