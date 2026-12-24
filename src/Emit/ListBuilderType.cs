using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;
using Members = Neemle.CSharpComposer.Builders.TypeBuilder<
    Neemle.CSharpComposer.Builders.TypeBuilder<Neemle.CSharpComposer.Builders.FileBuilder>>;

namespace LinqLite.Emit;

internal static class ListBuilderType
{
    private static readonly Dictionary<TerminalKind, Func<Members, CsType, Members>> Finishes = new()
    {
        { TerminalKind.ToList, ListBuilderMembers.ToList },
        { TerminalKind.ToArray, ListBuilderMembers.ToArray },
    };

    // For a result that holds more behind what is buffered.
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

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape)
    {
        if (!Uses(shape) && !UsedCompact(shape))
        {
            yield break;
        }

        var container = Cs.Document(Emitter.Version).Class(ListBuilderNames.Container).Modifier("file").Static();
        var item = ListBuilderNames.Item;
        var segment = Cs.Array(item, 1);
        container = InlineStruct(container, ListBuilderNames.Scratch, ListBuilderNames.ScratchLength, item);
        container = InlineStruct(container, ListBuilderNames.Segments, ListBuilderNames.SegmentsLength, segment);
        var kind = shape.Plan.Terminal.Kind;
        var behind = shape.AsksParts && (WrappedToArray.CountsFirst(shape) || WrappedToList.Tail(shape).Count > 0);
        // Over a wrapper the Skips of nothing leave a chain that may hold more behind the buffer, or may not.
        // A second body buffers the whole result, so it asks without room where the first one asks with it.
        Func<Members, CsType, Members>[] finishes =
            shape.SkipsAWrapper ? [Finishes[kind], WithRoom[kind]]
            : !behind ? [Finishes[kind]]
            : UsedCompact(shape) || !shape.Uniform ? [Finishes[kind], WithRoom[kind]]
            : [WithRoom[kind]];
        yield return Builder(container, finishes, shape.Segmented).End().Build().Types[0];
    }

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
        bool parted)
    {
        var item = ListBuilderNames.Item;
        var span = ListBuilderNames.SpanOf(item);
        var type = container.Struct(ListBuilderNames.Builder).Public().Ref()
            .Generic(ListBuilderNames.Element)
            .Field(span, ListBuilderNames.First).Private().End()
            .Field(span, ListBuilderNames.Current).Private().End()
            .Field(Cs.Generic(ListBuilderNames.Segments, item), ListBuilderNames.Held).Private().End()
            .Field(Cs.Type("int"), ListBuilderNames.Used).Private().End()
            .Field(Cs.Type("int"), ListBuilderNames.Full).Private().End()
            .Field(Cs.Type("int"), ListBuilderNames.Count).Private().End();
        type = ListBuilderMembers.Constructor(type, span);
        type = ListBuilderMembers.Add(type, item);
        type = ListBuilderMembers.Grow(type, item);
        type = finishes.Aggregate(type, (members, finish) => finish(members, item));
        type = ListBuilderMembers.CopyTo(type, item, parted);
        type = parted ? ListBuilderMembers.Size(type) : type;
        return ListBuilderMembers.Dispose(type).End();
    }
}
