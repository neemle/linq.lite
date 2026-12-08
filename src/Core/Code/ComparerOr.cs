// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`comparer ?? Comparer&lt;T&gt;.Default` (the `comparer ??= Comparer&lt;T&gt;.Default` of Min.cs and Max.cs), or `Comparer&lt;T&gt;.Default` alone when the call has no comparer (<paramref name="Comparer"/> is null); with <paramref name="Equality"/> the `IEqualityComparer&lt;T&gt;` and `EqualityComparer&lt;T&gt;.Default` of SequenceEqual.cs.</summary>
public sealed record ComparerOr(TypeRef Type, Expr? Comparer, bool Equality = false) : Expr;
