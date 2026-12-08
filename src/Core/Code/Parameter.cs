// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>A parameter of the helper, in the order the call site passes them.</summary>
public sealed record Parameter(int Id, string Hint, TypeRef Type);
