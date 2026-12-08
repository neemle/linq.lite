// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`collection.Contains(value)` of an `ICollection&lt;T&gt;` value: the collection's own answer, which a user collection may trace.</summary>
public sealed record CollectionContains(Expr Collection, Expr Value) : Expr;
