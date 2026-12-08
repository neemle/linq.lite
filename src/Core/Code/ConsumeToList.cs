// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>Collects the kept items in a growth buffer and returns them as a List with exactly their number as its capacity.</summary>
public sealed record ConsumeToList : Consumer;
