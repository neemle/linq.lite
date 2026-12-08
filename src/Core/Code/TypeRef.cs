// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>A type as the target language spells it. Core never parses or compares the text; it only carries it from the front to the emitter.</summary>
public sealed record TypeRef(string Display);
