// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>
/// A helper as a value: its parameters in call order, the slots its lambdas use, the construction-time checks in chain order, the body, the type it returns, the support kinds it needs and the type parameters it repeats from the enclosing method.
/// </summary>
public sealed record Program(
    System.Collections.Immutable.ImmutableArray<Parameter> Parameters,
    System.Collections.Immutable.ImmutableArray<SlotDecl> Slots,
    System.Collections.Immutable.ImmutableArray<Stmt> Checks,
    System.Collections.Immutable.ImmutableArray<Stmt> Body,
    TypeRef Returns,
    System.Collections.Immutable.ImmutableArray<SupportKind> Requires,
    System.Collections.Immutable.ImmutableArray<TypeParameterDecl> TypeParameters = default)
{
    /// <summary>The type parameters of the helper (8.1); none for a program that was not given any.</summary>
    public System.Collections.Immutable.ImmutableArray<TypeParameterDecl> TypeParameters { get; init; } = TypeParameters.IsDefault ? [] : TypeParameters;

    public System.Collections.Immutable.ImmutableArray<ProgramStage> Stages { get; init; } = [];

    public const int ChainFrom = 8;

    public bool Chained => Stages.Length >= ChainFrom;
}
