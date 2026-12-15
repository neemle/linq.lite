using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class CarrierBuilder
{
    public static CsTypeDeclaration Build(ChainShape shape)
    {
        var type = Fields(Header(shape), shape);
        foreach (var text in shape.ImplementedTexts)
        {
            var element = TypeText.Parse(text);
            type = type.Add(Enumerator(Cs.Generic("IEnumerator", element), Cs.Generic("IEnumerable", element)));
        }

        type = type.Add(Enumerator(Cs.Type("IEnumerator"), Cs.Type("IEnumerable")));
        if (shape.Pushes)
        {
            type = HeadPush.AddTo(type, shape);
        }
        else if (shape.ThroughInterface)
        {
            type = TerminalBuilder.AddInstanceTo(type, shape);
        }

        if (shape.Steps)
        {
            type = StepInterface.AddTo(type, shape);
        }

        return type.End().Build().Types[0];
    }

    private static TypeBuilder<FileBuilder> Header(ChainShape shape)
    {
        var type = Cs.Document(Emitter.Version).Class(shape.ClassName).Modifier("file").Sealed();
        foreach (var parameter in shape.Parameters)
        {
            type = type.Generic(parameter);
        }

        foreach (var text in shape.ImplementedTexts)
        {
            type = type.Base(Cs.Generic("IEnumerable", TypeText.Parse(text)));
        }

        if (shape.Pushes)
        {
            return type.Base(SourceInterfaces.SourceOf(shape.SignatureText(shape.Stages)));
        }

        type = shape.ThroughInterface ? type.Base(TerminalInterface.Type(shape)) : type;
        return shape.Steps ? type.Base(StepInterface.Type(shape)) : type;
    }

    private static TypeBuilder<FileBuilder> Fields(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        if (shape.PerSite)
        {
            type = type
                .Field(Cs.Nullable(shape.Carrier), ChainShape.FreeSlotName)
                .Attribute(Cs.Attribute(Cs.Type("ThreadStatic"))).Internal().Static().End();
        }

        type = type.Field(Cs.Nullable(shape.Root), ChainShape.SourceFieldName).Internal().End();
        if (shape.Pushes && shape.Seeks)
        {
            type = type.Field(Cs.Type("int"), ChainShape.IndexFieldName).Internal().End();
        }

        for (var stage = 0; stage < shape.Stages; stage++)
        {
            type = type.Field(Cs.Nullable(shape.Delegate(stage)), shape.Field(stage)).Internal().End();
        }

        return type;
    }

    private static CsMethod Enumerator(CsType enumerator, CsType enumerable) =>
        NodeFactory.ExplicitInterfaceMethod(
            enumerator,
            "GetEnumerator",
            enumerable,
            Cs.Throw(NodeFactory.New(Cs.Type("NotSupportedException"))));
}
