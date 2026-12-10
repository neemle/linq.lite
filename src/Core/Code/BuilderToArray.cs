// Part of the statement language of docs/design-stage-composition.md, 3.3.

namespace Neemle.LinqLite.Core.Code;

/// <summary>The items of a builder as one array of exactly their number (the shared empty array when there are none).</summary>
public sealed record BuilderToArray(LocalVar Builder, Expr? Extra = null) : Expr;
