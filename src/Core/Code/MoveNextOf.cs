// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`enumerator.MoveNext()` of an `IEnumerator&lt;T&gt;` local.</summary>
public sealed record MoveNextOf(LocalVar Enumerator) : Expr;
