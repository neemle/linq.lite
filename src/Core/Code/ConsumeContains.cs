// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>True for the first kept item that equals the value by `EqualityComparer&lt;T&gt;.Default`.</summary>
public sealed record ConsumeContains(Expr Value) : Consumer;
