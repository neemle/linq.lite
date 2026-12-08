// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>The loop over a leaf source (3.3).</summary>
public sealed record Enumerate(Expr Source, SourceKind Kind, TypeRef Element) : Producer;
