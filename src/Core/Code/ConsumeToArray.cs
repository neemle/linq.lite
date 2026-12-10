// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>Collects the kept items in a growth buffer and returns them as an array of exactly their number; the buffer goes back to the pool however the loop is left.</summary>
public sealed record ConsumeToArray(Expr? Extra = null) : Consumer;
