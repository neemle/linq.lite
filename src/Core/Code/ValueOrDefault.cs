// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`value.GetValueOrDefault()` of a nullable value; <paramref name="Type"/> is the type under the nullable (the default of it when there is no value).</summary>
public sealed record ValueOrDefault(Expr Value, TypeRef Type) : Expr;
