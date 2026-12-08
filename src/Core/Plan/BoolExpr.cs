// The structured predicate fact of docs/design-stage-composition.md, 3.6: a small typed expression tree the Roslyn front hands to Core.
namespace Neemle.LinqLite.Core.Plan;

public abstract record BoolExpr;

public sealed record BoolNot(BoolExpr Operand) : BoolExpr;

public sealed record BoolCompare(CompareOp Op, IntExpr Left, IntExpr Right) : BoolExpr;

/// <summary>And is both && and &amp;, Or is both || and |: the operands have no effect and cannot throw, so the short circuit is not observable.</summary>
public sealed record BoolBinary(BoolOp Op, BoolExpr Left, BoolExpr Right) : BoolExpr;

public enum CompareOp { Less, Greater, LessOrEqual, GreaterOrEqual, Equal, NotEqual }

public enum BoolOp { And, Or }
