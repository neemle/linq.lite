// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`collection.CopyTo(array, index)` of an `ICollection&lt;T&gt;` value: the collection's own copy, which a user collection may trace.</summary>
public sealed record CopyToArray(Expr Collection, Expr Array, Expr Index) : Stmt;
