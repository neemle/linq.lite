// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`comparer.Compare(left, right)` of an `IComparer&lt;T&gt;` value.</summary>
public sealed record CompareBy(Expr Comparer, Expr Left, Expr Right) : Expr;
