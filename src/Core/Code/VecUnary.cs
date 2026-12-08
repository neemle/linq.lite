// Part of the statement language of docs/design-stage-composition.md, 3.3 and 3.6 (the vector nodes).
namespace Neemle.LinqLite.Core.Code;

public enum VecUnaryOp { Negate, Complement }

/// <summary>`-v` and `~v` per lane (a mask is a vector whose lanes are all bits set or zero, so `~` is the logical not of a mask).</summary>
public sealed record VecUnary(VecUnaryOp Op, Expr Operand) : Expr;
