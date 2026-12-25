using System.Linq;

namespace LinqLite.Emit;

// A list the site cannot name is walked as the sequence its first link reads; a collection of that one leaves.
public sealed record ChainPlan(
    RootKind Root,
    string ElementType,
    EquatableArray<Stage> Stages,
    Terminal Terminal,
    EquatableArray<TypeParameter> TypeParameters,
    CollectionRoot? Collection = null,
    SourceCall? Opening = null,
    Location? RootLocation = null)
{
    public bool Optimized { get; init; } = true;

    public LanguageForm Language { get; init; }

    public bool Views => Terminal.Viewed || Stages.Any(stage => stage.Viewed);

    public bool ThroughSequence { get; init; }

    // The placeholder of the last link's result where the generated file cannot write its type.
    public string? Unwritten { get; init; }

    public bool Core { get; init; }

    public bool JoinsAWiderList => Root == RootKind.List && Stages.Length == 1 && Stages[0].Viewed
        && OperatorTraits.Joins(Stages[0].Operator);
}
