// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>The statements a producer and a consumer fold into, and the type they return.</summary>
public sealed record Folded(System.Collections.Immutable.ImmutableArray<Stmt> Body, TypeRef Returns);
