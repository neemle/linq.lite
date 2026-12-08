// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`CollectionsMarshal.SetCount(list, count)`: the count of a List set to a number of items that the caller then writes through a span of it, which the capacity of the List shows.</summary>
public sealed record ListSetCount(LocalVar List, Expr Count) : Stmt;
