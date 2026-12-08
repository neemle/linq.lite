// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>A binary operation; arithmetic is checked when asked (the BCL's own `checked` blocks, for example the count of Concat).</summary>
public sealed record Binary(BinaryOp Op, Expr Left, Expr Right, bool Checked = false) : Expr;
