// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`set.EnsureCapacity(0)` of a `HashSet&lt;T&gt;` local: the capacity it has now (the length of its entries; nothing is allocated for a capacity it already has).</summary>
public sealed record SetCapacity(LocalVar Set) : Expr;
