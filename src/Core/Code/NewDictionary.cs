// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`new Dictionary&lt;TKey, TValue&gt;(capacity, comparer)`; either argument is left out when it is null.</summary>
public sealed record NewDictionary(TypeRef Key, TypeRef Value, Expr? Capacity, Expr? Comparer) : Expr;
