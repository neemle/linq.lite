// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>The one place a local is declared; the builder refuses a second declaration of the same handle.</summary>
public sealed record Declare(LocalVar Local, Expr? Initializer) : Stmt;
