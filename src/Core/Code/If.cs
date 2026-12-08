// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

public sealed record If(Expr Condition, System.Collections.Immutable.ImmutableArray<Stmt> Then, System.Collections.Immutable.ImmutableArray<Stmt> Else) : Stmt;
