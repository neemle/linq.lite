// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>
/// `Single` and `SingleOrDefault` (Single.cs, `TryGetSingle`): the one item, or <paramref name="Missing"/> when there is none (no exception for the OrDefault forms, which return <paramref name="Default"/> or the default of the type); a second item is
/// <paramref name="More"/> as soon as it arrives. With a predicate the stream is filtered, so the items that reach the consumer are the matches and every later item is still tested, as the BCL's second loop does.
/// </summary>
public sealed record ConsumeSingle(bool OrDefault, ThrowKind Missing, ThrowKind More, Expr? Default = null) : Consumer;
