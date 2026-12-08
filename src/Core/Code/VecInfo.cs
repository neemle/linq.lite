// Part of the statement language of docs/design-stage-composition.md, 3.3 and 3.6 (the vector nodes).
namespace Neemle.LinqLite.Core.Code;

public enum VecInfoKind { IsHardwareAccelerated, Width }

/// <summary>What the machine says at run time: whether vectors are hardware accelerated (a bool) and how many ints a vector holds (an int).</summary>
public sealed record VecInfo(VecInfoKind Kind) : Expr;
