// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

public sealed record Unary(UnaryOp Op, Expr Operand) : Expr;
