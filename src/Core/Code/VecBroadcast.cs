// Part of the statement language of docs/design-stage-composition.md, 3.3 and 3.6 (the vector nodes).
namespace Neemle.LinqLite.Core.Code;

/// <summary>An int value in every lane of a vector.</summary>
public sealed record VecBroadcast(Expr Value) : Expr;
