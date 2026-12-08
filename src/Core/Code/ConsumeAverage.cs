// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`Average` of the numeric items (Average.cs): the first item starts the sum, the others are added checked, a count of long; the result is the sum over the count in <paramref name="Result"/>, narrowed to <paramref name="Final"/> when that differs (a float); over nullable items (<paramref name="Nullable"/>) the first item with a value starts the sum, an item with no value is skipped, and no value at all gives null.</summary>
public sealed record ConsumeAverage(TypeRef Accumulator, TypeRef Result, TypeRef Final, bool Nullable = false) : Consumer;
