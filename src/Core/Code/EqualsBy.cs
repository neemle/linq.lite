// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`comparer.Equals(left, right)` of an `IEqualityComparer&lt;T&gt;` value.</summary>
public sealed record EqualsBy(Expr Comparer, Expr Left, Expr Right) : Expr;
