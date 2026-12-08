// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`default(T)` as the item that a DefaultIfEmpty() gives (no value was passed): an item the sequence has, which a terminal that finds nothing (`DefaultOf`) is not.</summary>
public sealed record DefaultItem(TypeRef Type) : Expr;
