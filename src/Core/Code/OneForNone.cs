// Part of the statement language of docs/design-stage-composition.md, 3.3.

namespace Neemle.LinqLite.Core.Code;

/// <summary>`count == 0 ? 1 : count` with the count evaluated once (a pattern variable named by `Name`, which is no declared local): the count of DefaultIfEmpty is that of the sequence it wraps, one for none (the default item).</summary>
public sealed record OneForNone(Expr Count, LocalVar Name) : Expr;
