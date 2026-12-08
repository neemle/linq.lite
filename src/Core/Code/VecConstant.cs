// Part of the statement language of docs/design-stage-composition.md, 3.3 and 3.6 (the vector nodes).
namespace Neemle.LinqLite.Core.Code;

public enum VecConstantKind { Zero, AllBitsSet }

/// <summary>A vector with every lane zero, or with every bit of every lane set (the true mask).</summary>
public sealed record VecConstant(VecConstantKind Kind) : Expr;
