// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`Sum` of the numeric items: a checked sum in <paramref name="Accumulator"/> (a float is summed as a double), then the result as <paramref name="Result"/> (Sum.cs); over nullable items (<paramref name="Nullable"/>) an item with no value is skipped, and the result is never null.</summary>
public sealed record ConsumeSum(TypeRef Accumulator, TypeRef Result, bool Nullable = false) : Consumer;
