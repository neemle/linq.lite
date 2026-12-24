namespace LinqLite.Emit;

public sealed record ChainPlan(
    RootKind Root,
    string ElementType,
    EquatableArray<Stage> Stages,
    Terminal Terminal,
    EquatableArray<TypeParameter> TypeParameters,
    CollectionRoot? Collection = null,
    SourceCall? Opening = null)
{
    public bool Optimized { get; init; } = true;
}
