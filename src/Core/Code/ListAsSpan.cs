// Part of the statement language of docs/design-stage-composition.md, 3.3.

namespace Neemle.LinqLite.Core.Code;

/// <summary>The read-only span over the items of a List without a version check (`CollectionsMarshal.AsSpan`), which the BCL iterators of a List use for their answers. Read as an array: its Length and its indexer.</summary>
public sealed record ListAsSpan(Expr List, TypeRef Element) : Expr;
