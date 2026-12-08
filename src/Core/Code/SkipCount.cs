// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>Drops the first items (a counter; the count is read once, before the loop).</summary>
public sealed record SkipCount(Expr Count) : PipeStep;
