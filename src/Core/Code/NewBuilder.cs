// Part of the statement language of docs/design-stage-composition.md, 3.3.

namespace Neemle.LinqLite.Core.Code;

/// <summary>A new, empty growth buffer for elements of the given type. Needs the support kind of the builder.</summary>
public sealed record NewBuilder(TypeRef Element) : Expr;
