// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

public sealed record WriteAt(Expr Target, Expr Index, Expr Value, SourceKind Kind) : Stmt;
