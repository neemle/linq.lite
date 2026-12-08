// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`set.Add(value)` of a `HashSet&lt;T&gt;` local, the result ignored.</summary>
public sealed record SetAdd(LocalVar Set, Expr Value) : Stmt;
