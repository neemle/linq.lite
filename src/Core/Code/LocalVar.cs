// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>A local of a program. The handle is owned by the node that declares it; the emitter gives it a name.</summary>
public sealed record LocalVar(int Id, string Hint, TypeRef Type);
