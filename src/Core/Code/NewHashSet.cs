// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`new HashSet&lt;T&gt;(comparer)`, or `new HashSet&lt;T&gt;()` when the call has no comparer.</summary>
public sealed record NewHashSet(TypeRef Element, Expr? Comparer) : Expr;
