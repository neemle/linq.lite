// Part of the statement language of docs/design-stage-composition.md, 3.3.

namespace Neemle.LinqLite.Core.Code;

/// <summary>Adds a value to a List local (the result list of a fill that knows its count).</summary>
public sealed record ListAdd(LocalVar List, Expr Value) : Stmt;
