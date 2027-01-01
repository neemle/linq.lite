using System.Linq;

namespace LinqLite.Emit;

// One chain: a list the site cannot name is walked as its first link's sequence; Unwritten marks a hidden type.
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

    public bool Derived { get; init; }

    public string? Unwritten { get; init; }

    public bool Core { get; init; }

    // Names the methods of a twin chain apart from those of the chain that hands on to it.
    public string Marker { get; init; } = string.Empty;

    public bool JoinsAWiderList => Root == RootKind.List && Stages.Length == 1 && Stages[0].Viewed
        && OperatorTraits.Joins(Stages[0].Operator);
}
