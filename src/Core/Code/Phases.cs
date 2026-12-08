// Part of the statement language of docs/design-stage-composition.md, 3.3.
using System.Collections.Immutable;

namespace Neemle.LinqLite.Core.Code;

/// <summary>
/// Sequential parts that share one consumer (3.2): the <paramref name="Prepended"/> values, the items of <paramref name="Inner"/> (a flat producer: steps over an enumeration, whose enumerator is taken when the prepended values are used up and
/// disposed when it is exhausted) and the <paramref name="Appended"/> values, in that order. This is what `AppendPrepend1Iterator.MoveNext` and `AppendPrependN.MoveNext` do.
/// </summary>
public sealed record Phases(ImmutableArray<Expr> Prepended, Producer Inner, ImmutableArray<Expr> Appended, TypeRef Element) : Producer;
