// Part of the statement language of docs/design-stage-composition.md, 3.3.
using System.Collections.Immutable;

namespace Neemle.LinqLite.Core.Code;

/// <summary>
/// Keeps the last item (a forward scan: the predicate of the steps runs on every item, in order) and, after the loop, applies <paramref name="ThenMap"/> to it once, as the BCL's selecting iterators do (`_selector(last)` after the scan).
/// </summary>
public sealed record ConsumeLast(bool OrDefault, ThrowKind Missing = ThrowKind.NoElements, ImmutableArray<SlotId> ThenMap = default, TypeRef? Output = null) : Consumer;
