// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`new List&lt;T&gt;((IEnumerable&lt;T&gt;)source)`: the List constructor over a sequence, which copies a collection by its count and `CopyTo` and adds the items of anything else one by one (`Enumerable.ToList` of a source that is no iterator).</summary>
public sealed record NewListOf(TypeRef Element, Expr Source) : Expr;
