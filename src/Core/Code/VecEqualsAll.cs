// Part of the statement language of docs/design-stage-composition.md, 3.3 and 3.6 (the vector nodes).
namespace Neemle.LinqLite.Core.Code;

/// <summary>True when every lane of the two vectors is equal (a bool).</summary>
public sealed record VecEqualsAll(Expr Left, Expr Right) : Expr;
