// Part of the statement language of docs/design-stage-composition.md, 3.3.

namespace Neemle.LinqLite.Core.Code;

/// <summary>`EqualityComparer&lt;T&gt;.Default.Equals(left, right)`: how the BCL compares an element with the value of Contains when no comparer is given.</summary>
public sealed record EqDefault(TypeRef Type, Expr Left, Expr Right) : Expr;
