// Part of the statement language of docs/design-stage-composition.md, 3.3 and 8.1.
using System.Collections.Immutable;

namespace Neemle.LinqLite.Core.Code;

/// <summary>A type parameter of the helper: the name the text of the lambdas and the types use, and its constraints as the front spells them (`class`, `struct`, `unmanaged`, `notnull`, `new()` or a type); Core never parses them.</summary>
public sealed record TypeParameterDecl(string Name, ImmutableArray<string> Constraints);
