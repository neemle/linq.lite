// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>A per-item step over a producer.</summary>
public sealed record Pipe(Producer Source, PipeStep Step) : Producer;
