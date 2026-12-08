// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>A typed jump of a producer. The emitter turns it into `continue`, `break` or a `goto` with a label, from the nesting of the loops, and emits a label only where a jump to it exists (8.4).</summary>
public sealed record Edge(int Id, EdgeKind Kind, LevelId? Level) : Stmt;
