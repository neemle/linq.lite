using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class CarrierBuilder
{
    public static CsTypeDeclaration Build(ChainShape shape)
    {
        var type = Fields(Header(shape), shape);
        if (!shape.Steps)
        {
            type = Enumerators(type, shape);
        }

        if (shape.ThroughInterface)
        {
            type = TerminalBuilder.AddInstanceTo(type, shape);
        }

        if (shape.Steps)
        {
            type = StepClass.AddTo(type, shape);
        }

        return type.End().Build().Types[0];
    }

    public static CsMethod Enumerator(CsType enumerator, CsType enumerable) =>
        NodeFactory.ExplicitInterfaceMethod(
            enumerator,
            "GetEnumerator",
            enumerable,
            Cs.Throw(NodeFactory.New(Cs.Type("NotSupportedException"))));

    private static TypeBuilder<FileBuilder> Enumerators(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        foreach (var text in shape.ImplementedTexts)
        {
            var element = TypeText.Parse(text);
            type = type.Add(Enumerator(Cs.Generic("IEnumerator", element), Cs.Generic("IEnumerable", element)));
        }

        return type.Add(Enumerator(Cs.Type("IEnumerator"), Cs.Type("IEnumerable")));
    }

    private static TypeBuilder<FileBuilder> Header(ChainShape shape)
    {
        var type = Cs.Document(Emitter.Version).Class(shape.ClassName).Modifier("file").Sealed();
        foreach (var parameter in shape.Parameters)
        {
            type = type.Generic(parameter);
        }

        if (shape.Steps)
        {
            type = type.Base(StepClass.Type(shape));
        }
        else
        {
            foreach (var text in shape.ImplementedTexts)
            {
                type = type.Base(Cs.Generic("IEnumerable", TypeText.Parse(text)));
            }
        }

        return shape.ThroughInterface ? type.Base(TerminalInterface.Type(shape)) : type;
    }

    private static TypeBuilder<FileBuilder> Fields(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        if (shape.PerSite && shape.Level == 1)
        {
            type = type
                .Field(Cs.Nullable(shape.Carrier), ChainShape.FreeSlotName)
                .Attribute(Cs.Attribute(Cs.Type("ThreadStatic"))).Internal().Static().End();
        }

        if (shape.Level == 1)
        {
            type = type.Field(Cs.Nullable(shape.Root), ChainShape.SourceFieldName).Internal().End();
        }

        for (var stage = shape.FirstStage; stage < shape.Stages; stage++)
        {
            type = type.Field(Cs.Nullable(shape.Delegate(stage)), shape.Field(stage)).Internal().End();
        }

        return Links(type, shape);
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
