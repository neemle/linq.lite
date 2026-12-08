// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>Next: this item is dropped, take the next one. Stop: the loop of the level takes no more items. Done: the whole enumeration is over (3.3).</summary>
public enum EdgeKind { Next, Stop, Done }
