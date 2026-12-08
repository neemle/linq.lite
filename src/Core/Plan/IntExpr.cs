// The structured predicate fact of docs/design-stage-composition.md, 3.6: a small typed expression tree the Roslyn front hands to Core.
namespace Neemle.LinqLite.Core.Plan;

public abstract record IntExpr;

/// <summary>The lambda parameter, the array element.</summary>
public sealed record IntElement : IntExpr;

/// <summary>A literal or a folded constant expression (int.MaxValue, a const).</summary>
public sealed record IntConstant(int Value) : IntExpr;

/// <summary>Captures[Index] of the predicate: a non-const local or parameter of type int, not ref, out or in.</summary>
public sealed record IntCapture(int Index) : IntExpr;

public sealed record IntUnary(IntUnaryOp Op, IntExpr Operand) : IntExpr;

public sealed record IntBinary(IntBinaryOp Op, IntExpr Left, IntExpr Right) : IntExpr;

/// <summary>A shift by a literal count from 0 to 31.</summary>
public sealed record IntShift(ShiftOp Op, IntExpr Operand, int Count) : IntExpr;

/// <summary>c ? a : b with int results.</summary>
public sealed record IntSelect(BoolExpr Condition, IntExpr WhenTrue, IntExpr WhenFalse) : IntExpr;

public enum IntUnaryOp { Negate, Complement }

public enum IntBinaryOp { Add, Subtract, Multiply, And, Or, Xor }

public enum ShiftOp { ShiftLeft, ShiftRight }
