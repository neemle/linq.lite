using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// What the links of a chain hand each other: the root's values and the lambdas, as every sequence type returned.
internal static class FrameCarrier
{
    public const string SourceField = "_source";

    public const string SizeField = "_size";

    public static CsTypeDeclaration Declaration(CorePlan plan, FrameSource root)
    {
        // A generated root returns the carrier itself, so it is a sequence of the root's element too.
        var made = plan.Stages.Select(node => node.Output);
        var outputs = (root.IsGenerated ? made.Prepend(plan.First.Source.Element) : made)
            .DistinctBy(TypeText.RunTimeType)
            .ToList();
        var type = Cs.Document(Emitter.Version).Class(FrameNames.Carrier).Modifier("file").Sealed();
        type = outputs.Aggregate(type, (header, text) => header.Base(FrameNames.Sequence(text)));
        foreach (var value in root.Held)
        {
            type = type.Field(value.Declared, value.Field).Internal().End();
        }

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
