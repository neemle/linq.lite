using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class CarrierBuilder
{
    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape)
    {
        var under = Under(shape);
        return [.. under.Select((element, level) => Level(shape, element, level)), Build(shape)];
    }

    private static CsTypeDeclaration Build(ChainShape shape)
    {
        var type = Fields(Header(shape), shape);
        if (!shape.Steps)
        {
            type = Enumerators(type, shape);
        }

        if (shape.ThroughInterface)
        {
            type = shape.Stepped ? SteppedForm.AddTo(type, shape) : TerminalBuilder.AddInstanceTo(type, shape);
            type = shape.SizeOptimised.Terminal is { } compact
                ? TerminalBuilder.AddInstanceTo(type, compact)
                : type;
        }

        if (shape.Steps)
        {
            type = StepClass.AddTo(type, shape);
        }
        else if (shape.Objects.Count > 1)
        {
            type = CarrierRelease.AddTo(type, shape);
        }

        type = shape.OrderedTexts.Aggregate(type, Refusing);
        type = CarrierBounds.AddTo(type, shape);
        return type.End().Build().Types[0];
    }

    private static TypeBuilder<FileBuilder> Refusing(TypeBuilder<FileBuilder> type, string text)
    {
        var key = Cs.TypeParameter("TKey");
        var comparer = Cs.Generic("global::System.Collections.Generic.IComparer", key);
        return type.Method(ChainShape.OrderedSequence(text), "CreateOrderedEnumerable").Public().Generic("TKey")
            .Parameter(Cs.Generic("global::System.Func", TypeText.Parse(text), key), "keySelector")
            .Parameter(Cs.Nullable(comparer), "comparer")
            .Parameter(Cs.Type("bool"), "descending")
            .Body(Cs.Throw(NodeFactory.New(Cs.Type("global::System.NotSupportedException"))))
            .End();
    }

    public static CsMethod Enumerator(CsType enumerator, CsType enumerable) =>
        NodeFactory.ExplicitInterfaceMethod(
            enumerator,
            "GetEnumerator",
            enumerable,
            Cs.Throw(NodeFactory.New(Cs.Type("NotSupportedException"))));

    public static CsMethod Enumerator(string element, bool hides = false)
    {
        var item = TypeText.Parse(element);
        var named = Enumerator(Cs.Generic("IEnumerator", item), Cs.Generic("IEnumerable", item));
        return InterfaceName.Fits(element)
            ? named
            : named with
            {
                ExplicitInterface = null,
                Modifiers = new Values<string>(hides ? ["public", "new"] : ["public"]),
            };
    }

    // A class takes one public GetEnumerator: each sequence too long to be named, but the last, has a level under it.
    private static IReadOnlyList<string> Under(ChainShape shape) => shape.Steps
        ? []
        : [.. shape.ImplementedTexts.Where(text => !InterfaceName.Fits(text)).SkipLast(1)];

    private static CsTypeDeclaration Level(ChainShape shape, string element, int level)
    {
        var type = Declared(shape, LevelName(shape, level));
        type = Below(shape, level).Aggregate(type, (header, parent) => header.Base(parent))
            .Base(Cs.Generic("IEnumerable", TypeText.Parse(element)))
            .Add(Enumerator(element, level > 0));
        type = level > 0 ? type : type.Add(Enumerator(Cs.Type("IEnumerator"), Cs.Type("IEnumerable")));
        return type.End().Build().Types[0];
    }

    private static string LevelName(ChainShape shape, int level) => shape.ClassName + "Sequence" + level;

    private static IEnumerable<CsType> Below(ChainShape shape, int levels)
    {
        if (levels == 0)
        {
            return shape.HoldsTheCursor ? [SteppedForm.EndType] : [];
        }

        var level = Cs.Type(LevelName(shape, levels - 1));
        return [shape.Parameters.Count == 0 ? level : level.Generic([.. shape.Parameters.Select(Cs.TypeParameter)])];
    }

    private static TypeBuilder<FileBuilder> Enumerators(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        var under = Under(shape);
        type = shape.ImplementedTexts.Except(under)
            .Aggregate(type, (declared, text) => declared.Add(Enumerator(text, under.Count > 0)));

        return type.Add(Enumerator(Cs.Type("IEnumerator"), Cs.Type("IEnumerable")));
    }

    private static TypeBuilder<FileBuilder> Header(ChainShape shape)
    {
        var type = Declared(shape, shape.ClassName).Sealed();
        return Parents(shape).Aggregate(type, (header, parent) => header.Base(parent));
    }

    private static TypeBuilder<FileBuilder> Declared(ChainShape shape, string name) => shape.Parameters.Aggregate(
        Cs.Document(Emitter.Version).Class(name).Modifier("file"),
        (type, parameter) => type.Generic(parameter));

    private static IEnumerable<CsType> Parents(ChainShape shape) =>
    [
        .. shape.Steps ? [Stepping(shape)] : Implemented(shape),
        .. shape.ThroughInterface ? new[] { TerminalInterface.Type(shape) } : [],
    ];

    private static CsType Stepping(ChainShape shape) => shape.HoldsTheCursor && SteppedForm.EndsInItsStep(shape)
        ? SteppedForm.StepType(shape)
        : StepClass.Type(shape);

    private static IEnumerable<CsType> Implemented(ChainShape shape)
    {
        var under = Under(shape);
        return
        [
            .. Below(shape, under.Count),
            .. shape.ImplementedTexts.Except(under).Select(text => Cs.Generic("IEnumerable", TypeText.Parse(text))),
            .. shape.OrderedTexts.Select(ChainShape.OrderedSequence),
        ];
    }

    private static TypeBuilder<FileBuilder> Fields(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        if (shape.PerSite && shape.Level == 1)
        {
            type = SlotStripes.AddTo(type, shape.Carrier, string.Empty);
        }

        if (shape.Level == 1)
        {
            var held = shape.OverGenerated ? shape.Root : Cs.Nullable(shape.Root);
            type = type.Field(held, ChainShape.SourceFieldName).Internal().End();
        }

        type = shape.HoldsTheCursor ? SteppedForm.Fields(type, shape) : type;

        for (var stage = shape.FirstStage; stage < shape.Stages; stage++)
        {
            type = Held(type, shape, stage);
        }

        type = CarrierScratch.Uses(shape, shape.FirstStage, shape.Stages).Aggregate(type, CarrierScratch.Fields);

        foreach (var (bound, name) in CountState.Fields(shape))
        {
            type = type.Field(bound, name).Internal().End();
        }

        return Links(type, shape);
    }

    // An item is held in exactly its element type: a '?' would make another type of a value element.
    private static TypeBuilder<FileBuilder> Held(TypeBuilder<FileBuilder> type, ChainShape shape, int stage)
    {
        var at = 0;
        foreach (var argument in shape.Plan.Stages[stage].Rest)
        {
            var held = Cs.Nullable(TypeText.Parse(argument.Type));
            type = type.Field(held, shape.RestField(stage, at++)).Internal().End();
        }

        if (!shape.Holds(stage) || (shape.Counted(stage) && !shape.AsWritten))
        {
            return type;
        }

        if (shape.Counted(stage) || shape.IsGeneratedOperand(stage))
        {
            return type.Field(shape.HeldType(stage), shape.Field(stage)).Internal().End();
        }

        return shape.IsReference(stage)
            ? type.Field(Cs.Nullable(shape.Delegate(stage)), shape.Field(stage)).Internal().End()
            : type.Field(shape.Delegate(stage), shape.Field(stage)).Internal()
                .Initialize(NodeFactory.NullForgiving(NodeFactory.Default())).End();
    }

    private static TypeBuilder<FileBuilder> Links(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        if (shape.Level > 1)
        {
            var previous = shape.Carriers[shape.Level - 2].Carrier;
            type = type.Field(Cs.Nullable(previous), StepClass.Previous).Internal().End();
        }

        if (shape.Next is not { } next)
        {
            return type;
        }

        var spare = shape.Steps && next.Kind == LevelKind.Select ? Cs.Type("StepLink") : next.Carrier;
        return type.Field(Cs.Nullable(spare), StepClass.Spare).Internal().End();
    }
}
