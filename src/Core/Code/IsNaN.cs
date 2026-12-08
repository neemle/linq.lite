// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`T.IsNaN(value)` of a float or a double (<paramref name="Type"/> is that type).</summary>
public sealed record IsNaN(Expr Value, TypeRef Type) : Expr;
