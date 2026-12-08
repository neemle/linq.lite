// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>The count of a source as the BCL reads it: Length of an array, Count of a List.</summary>
public sealed record ReadCount(Expr Source, SourceKind Kind) : Expr;
