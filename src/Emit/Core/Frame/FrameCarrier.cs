using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// What the links of a chain hand each other: the source and the lambdas, as every sequence type a link returns.
internal static class FrameCarrier
{
    public const string SourceField = "_source";

    public static CsTypeDeclaration Declaration(CorePlan plan, CsType source)
    {
        var outputs = plan.Stages.Select(node => node.Output).DistinctBy(TypeText.RunTimeType).ToList();
        var type = Cs.Document(Emitter.Version).Class(FrameNames.Carrier).Modifier("file").Sealed();
        type = outputs.Aggregate(type, (header, text) => header.Base(FrameNames.Sequence(text)));
        type = type.Field(Cs.Nullable(source), SourceField).Internal().End();
        foreach (var node in plan.Stages)
        {
            var held = Cs.Nullable(TypeText.Parse(node.Lambda.DelegateType));
            type = type.Field(held, FrameNames.Field(node)).Internal().End();
        }

        type = outputs.Aggregate(type, (members, text) => members.Add(CarrierBuilder.Enumerator(text)));
        var untyped = CarrierBuilder.Enumerator(Cs.Type("IEnumerator"), Cs.Type("IEnumerable"));
        return type.Add(untyped).End().Build().Types[0];
    }
}
