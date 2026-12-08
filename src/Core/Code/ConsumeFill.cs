// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>Writes each kept item into <paramref name="Target"/> (an array, or a List whose count was set) at <paramref name="Index"/> and moves the index on (the loop of a result that was allocated at its exact size first, as `AppendPrepend1Iterator.ToArray` and `IteratorSelectIterator.Fill` write it); it returns nothing, the caller's statements follow it.</summary>
public sealed record ConsumeFill(LocalVar Target, LocalVar Index, SourceKind Kind = SourceKind.Array) : Consumer;
