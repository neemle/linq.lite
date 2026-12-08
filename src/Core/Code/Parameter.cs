// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>A parameter of the helper, in the order the call site passes them. <see cref="Exact"/> is a name the front has written into the text of a lambda (the captured variable of an inlined lambda): it is used as it is, and a clash with the host is refused.</summary>
public sealed record Parameter(int Id, string Hint, TypeRef Type, bool Exact = false);
