// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>
/// `Min` or `Max` of the numeric items (Min.cs, Max.cs, MaxMin.cs): the first item starts the value, a later one replaces it when it is smaller (larger). A float or a double has the order of the BCL that puts NaN below every value: Min stops at the first
/// NaN, Max skips the NaNs at the start. No item is the exception of no elements; over nullable items (<paramref name="Nullable"/>) the items with no value are skipped and no value at all gives null.
/// </summary>
public sealed record ConsumeExtreme(bool Max, bool Floating, bool Nullable = false) : Consumer;
