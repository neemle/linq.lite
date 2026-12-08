// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`CollectionsMarshal.AsSpan(list)[index] = value`: a write into an item of a List whose count was set with <see cref="ListSetCount"/>, as the BCL's `Fill` writes a node list into the span it got from `SetCountAndGetSpan`.</summary>
public sealed record ListWriteAt(LocalVar List, Expr Index, Expr Value) : Stmt;
