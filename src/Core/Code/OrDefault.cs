// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>
/// The items of <paramref name="Inner"/>, or when it has none the one item <paramref name="Default"/> (what `DefaultIfEmptyIterator.MoveNext` does): the enumerator of the inner producer is taken when the first item is asked for. When the inner producer is the source itself,
/// its enumerator stays open while the default item is delivered and is disposed when the iterator is asked for the next one, as the BCL leaves it (an iterator of the chain disposes its own source when it ends, so then it is closed first).
/// </summary>
public sealed record OrDefault(Producer Inner, Expr Default, TypeRef Element) : Producer;
