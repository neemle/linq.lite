// Part of the statement language of docs/design-stage-composition.md, 3.3 and 3.6 (the vector nodes).
namespace Neemle.LinqLite.Core.Code;

/// <summary>The sum of the lanes of a vector, unchecked (an int).</summary>
public sealed record VecSum(Expr Vector) : Expr;
