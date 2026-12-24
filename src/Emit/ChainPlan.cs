using System.Linq;

namespace LinqLite.Emit;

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

    // A list the site cannot name, walked as the sequence its first link reads; a collection of that one leaves.
    public bool ThroughSequence { get; init; }

    // The one join over a List<T> of a derived element: the reference sees no ICollection of the element read.
    public bool JoinsAWiderList => Root == RootKind.List && Stages.Length == 1 && Stages[0].Viewed
        && OperatorTraits.Joins(Stages[0].Operator);
}
