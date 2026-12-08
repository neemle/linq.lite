// Part of the statement language of docs/design-stage-composition.md, 3.3.

namespace Neemle.LinqLite.Core.Code;

/// <summary>The items of a builder as a List with exactly their number as its capacity.</summary>
public sealed record BuilderToList(LocalVar Builder) : Expr;
