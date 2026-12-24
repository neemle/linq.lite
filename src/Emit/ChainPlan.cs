namespace LinqLite.Emit;

public sealed record ChainPlan(
    RootKind Root,
    string ElementType,
    EquatableArray<Stage> Stages,
    Terminal Terminal,
    EquatableArray<TypeParameter> TypeParameters)
{
    public LanguageForm Language { get; init; }
}
