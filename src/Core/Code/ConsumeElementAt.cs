// Part of the statement language of docs/design-stage-composition.md, 3.3.
using System.Collections.Immutable;

namespace Neemle.LinqLite.Core.Code;

/// <summary>
/// The item at an index of the kept items: a negative index never takes the enumerator, each kept item counts the index down, and the item that finds it is mapped by <paramref name="ThenMap"/> once (the BCL maps only the item it returns).
/// </summary>
public sealed record ConsumeElementAt(
    Expr Index, bool OrDefault, ImmutableArray<SlotId> ThenMap = default, TypeRef? Output = null,
    LocalVar? Counter = null) : Consumer;
