// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>
/// `Min` or `Max` of a generic type (Min.cs, Max.cs) with <paramref name="Comparer"/> (null for `Comparer&lt;T&gt;.Default`). A type that accepts null skips the null items and gives null when there is no other; a type that does not throws for no items. A smaller (larger) item replaces the value.
/// The BCL tests `comparer == Comparer&lt;T&gt;.Default` to call the default comparer without the interface: the same comparison, so one call of `comparer.Compare` stands for both, and the shortcut for the primitive integers (MinMaxInteger) gives the same answer as the loop.
/// </summary>
public sealed record ConsumeGenericExtreme(bool Max, TypeRef Type, bool AcceptsNull, Expr? Comparer = null) : Consumer;
