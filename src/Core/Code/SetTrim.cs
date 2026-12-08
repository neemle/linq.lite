// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`set.TrimExcess()` of a `HashSet&lt;T&gt;` local.</summary>
public sealed record SetTrim(LocalVar Set) : Stmt;
