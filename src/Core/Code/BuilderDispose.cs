// Part of the statement language of docs/design-stage-composition.md, 3.3.

namespace Neemle.LinqLite.Core.Code;

/// <summary>Gives the buffer of a builder back to the pool; safe to repeat and after the result was taken.</summary>
public sealed record BuilderDispose(LocalVar Builder) : Stmt;
