// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>Add every item to a `HashSet&lt;T&gt;` built with the comparer (the loop of `new HashSet&lt;T&gt;(source, comparer)`: UnionWith, an add of each item in order).</summary>
public sealed record ConsumeToHashSet(TypeRef Element, Expr? Comparer = null) : Consumer;
