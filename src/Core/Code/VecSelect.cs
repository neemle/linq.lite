// Part of the statement language of docs/design-stage-composition.md, 3.3 and 3.6 (the vector nodes).
namespace Neemle.LinqLite.Core.Code;

/// <summary>Per lane, the lane of <paramref name="WhenTrue"/> where the mask is set and the lane of <paramref name="WhenFalse"/> where it is not.</summary>
public sealed record VecSelect(Expr Mask, Expr WhenTrue, Expr WhenFalse) : Expr;
