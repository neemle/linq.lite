// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>For a stream filtered by the negation of the predicate of `All`: false at the first item, true when there is none.</summary>
public sealed record ConsumeAll : Consumer;
