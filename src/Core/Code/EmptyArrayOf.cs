// Part of the statement language of docs/design-stage-composition.md, 3.3.

namespace Neemle.LinqLite.Core.Code;

/// <summary>`Array.Empty&lt;T&gt;()`: the empty array the BCL returns for an empty source.</summary>
public sealed record EmptyArrayOf(TypeRef Element) : Expr;
