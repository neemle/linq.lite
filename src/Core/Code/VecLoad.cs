// Part of the statement language of docs/design-stage-composition.md, 3.3 and 3.6 (the vector nodes).
namespace Neemle.LinqLite.Core.Code;

/// <summary>A vector of the width of the machine read from an int array at an index, unchecked (the caller has shown that the whole vector lies inside the array).</summary>
public sealed record VecLoad(Expr Array, Expr Index) : Expr;
