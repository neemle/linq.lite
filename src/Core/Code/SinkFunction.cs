// Part of the statement language of docs/design-stage-composition.md, 3.3.
using System.Collections.Immutable;

namespace Neemle.LinqLite.Core.Code;

/// <summary>
/// The consumer of a producer with several yield points as a local function `bool Function(T Item)` (consumer shape 3
/// of 3.3): the statements of the consumer for one item, once, over the locals declared before it. The function returns
/// true to take the next item and false to end the enumeration; <see cref="SinkReturn"/> is the return of its body, and
/// an edge of the body goes to the next item (`SinkReturn(true)`) or is gone.
/// </summary>
public sealed record SinkFunction(LocalVar Function, LocalVar Item, ImmutableArray<Stmt> Body) : Stmt;
