// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`list.AddRange((IEnumerable&lt;T&gt;)source)`: the List's own AddRange, which copies a collection by its count and `CopyTo` and enumerates anything else, adding item by item.</summary>
public sealed record ListAddRange(LocalVar List, Expr Source, TypeRef Element) : Stmt;
