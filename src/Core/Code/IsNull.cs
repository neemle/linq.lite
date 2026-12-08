// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`value is null` (`value is not null` when <paramref name="Negated"/>): the pattern test, which no user-defined `==` can answer differently.</summary>
public sealed record IsNull(Expr Value, bool Negated = false) : Expr;
