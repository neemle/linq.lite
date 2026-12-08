// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>The check of an argument at construction time (`ArgumentNullException.ThrowIfNull(value, name)`).</summary>
public sealed record NullCheck(Expr Value, string ParameterName) : Stmt;
