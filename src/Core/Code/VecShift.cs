// Part of the statement language of docs/design-stage-composition.md, 3.3 and 3.6 (the vector nodes).
namespace Neemle.LinqLite.Core.Code;

/// <summary>A shift of every lane by a literal count (0 to 31): left, or right with the sign kept.</summary>
public sealed record VecShift(bool Left, Expr Operand, int Count) : Expr;
