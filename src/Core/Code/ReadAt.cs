// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>The element at an index of an array or a List.</summary>
public sealed record ReadAt(Expr Source, Expr Index, SourceKind Kind) : Expr;
