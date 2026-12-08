// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`value as T`: the reference conversion that is null when the value is not a T (the interface tests of SequenceEqual.cs, which the BCL writes with `is`).</summary>
public sealed record AsType(Expr Value, TypeRef Type) : Expr;
