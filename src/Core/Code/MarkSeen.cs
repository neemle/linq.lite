// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>A step that records that an item went by: `flag = true`. The fold of <see cref="OrDefault"/> puts it behind the steps of the inner producer, so that the default item is given only when none reached it.</summary>
public sealed record MarkSeen(LocalVar Flag) : PipeStep;
