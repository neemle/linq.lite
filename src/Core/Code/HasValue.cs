// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`value.HasValue` of a nullable value.</summary>
public sealed record HasValue(Expr Value) : Expr;
