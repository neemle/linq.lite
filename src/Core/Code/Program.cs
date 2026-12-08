// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>
/// A helper as a value: its parameters in call order, the slots its lambdas use, the construction-time checks in chain order, the body, the type it returns and the support kinds it needs.
/// </summary>
public sealed record Program(
    System.Collections.Immutable.ImmutableArray<Parameter> Parameters,
    System.Collections.Immutable.ImmutableArray<SlotDecl> Slots,
    System.Collections.Immutable.ImmutableArray<Stmt> Checks,
    System.Collections.Immutable.ImmutableArray<Stmt> Body,
    TypeRef Returns,
    System.Collections.Immutable.ImmutableArray<SupportKind> Requires);
