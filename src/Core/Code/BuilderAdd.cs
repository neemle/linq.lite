// Part of the statement language of docs/design-stage-composition.md, 3.3.

namespace Neemle.LinqLite.Core.Code;

/// <summary>Adds a value to the growth buffer behind ToArray of a stream (Runtime ArrayBuilder, design 17.3).</summary>
public sealed record BuilderAdd(LocalVar Builder, Expr Value) : Stmt;
