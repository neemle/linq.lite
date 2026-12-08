// Part of the statement language of docs/design-stage-composition.md, 3.3 and 3.6 (the vector nodes).
namespace Neemle.LinqLite.Core.Code;

/// <summary>The first six are the unchecked operators per lane; the others compare per lane and give a mask (all bits set where it holds, zero where it does not).</summary>
public enum VecBinaryOp { Add, Subtract, Multiply, And, Or, Xor, Less, Greater, LessOrEqual, GreaterOrEqual, Equal }

public sealed record VecBinary(VecBinaryOp Op, Expr Left, Expr Right) : Expr;
