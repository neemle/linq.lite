using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class CarrierBuilder
{
    public static CsTypeDeclaration Build(ChainShape shape)
    {
        var type = Cs.Document(Emitter.Version).Class(ChainShape.CarrierName).Modifier("file").Sealed();
        foreach (var parameter in shape.TypeParameters)
        {
            type = type.Generic(parameter.Name, [.. parameter.Constraints.Select(ConstraintText.Parse)]);
        }

        foreach (var text in shape.DistinctElementTexts)
        {
            type = type.Base(Cs.Generic("IEnumerable", TypeText.Parse(text)));
        }

        type = type
            .Field(Cs.Nullable(shape.Carrier), ChainShape.FreeSlotName).Attribute(Cs.Attribute(Cs.Type("ThreadStatic"))).Internal().Static().End()
            .Field(Cs.Nullable(shape.Root), ChainShape.SourceFieldName).Internal().End();
        for (var stage = 0; stage < shape.Plan.Stages.Length; stage++)
        {
            type = type.Field(Cs.Nullable(shape.Delegate(stage)), shape.Field(stage)).Internal().End();
        }

        foreach (var text in shape.DistinctElementTexts)
        {
            var element = TypeText.Parse(text);
            type = type.Add(Enumerator(Cs.Generic("IEnumerator", element), Cs.Generic("IEnumerable", element)));
        }

        return type.Add(Enumerator(Cs.Type("IEnumerator"), Cs.Type("IEnumerable"))).End().Build().Types[0];
    }

    private static CsMethod Enumerator(CsType enumerator, CsType enumerable) =>
        NodeFactory.ExplicitInterfaceMethod(
            enumerator,
            "GetEnumerator",
            enumerable,
            Cs.Throw(NodeFactory.New(Cs.Type("NotSupportedException"))));
}
