// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>Adds each kept item to <paramref name="List"/> with `Add`, so that the List grows as the BCL's `AddRange` of an enumerable makes it grow; it returns nothing, the caller's statements follow it.</summary>
public sealed record ConsumeAddTo(LocalVar List) : Consumer;
