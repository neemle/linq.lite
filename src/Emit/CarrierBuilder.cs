using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class CarrierBuilder
{
    public static CsTypeDeclaration Build(ChainShape shape)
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
            type = type.Base(SourceInterfaces.SourceOf(shape.SignatureText(shape.Stages)));
        }
        else if (shape.ThroughInterface)
        {
            type = type.Base(TerminalInterface.Type(shape));
        }

        type = type
            .Field(Cs.Nullable(shape.Carrier), ChainShape.FreeSlotName).Attribute(Cs.Attribute(Cs.Type("ThreadStatic"))).Internal().Static().End()
            .Field(Cs.Nullable(shape.Root), ChainShape.SourceFieldName).Internal().End();
        for (var stage = 0; stage < shape.Stages; stage++)
        {
            type = type.Field(Cs.Nullable(shape.Delegate(stage)), shape.Field(stage)).Internal().End();
        }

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

        return type.End().Build().Types[0];
    }

    private static CsMethod Enumerator(CsType enumerator, CsType enumerable) =>
        NodeFactory.ExplicitInterfaceMethod(
            enumerator,
            "GetEnumerator",
            enumerable,
            Cs.Throw(NodeFactory.New(Cs.Type("NotSupportedException"))));
}
