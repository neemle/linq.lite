// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>A conversion of a numeric value to another numeric type (`(double)value`): the widening of an accumulator and the narrowing of a result, as `TResult.CreateChecked` and `CreateTruncating` do for the types of Sum and Average.</summary>
public sealed record ConvertTo(Expr Value, TypeRef To) : Expr;
