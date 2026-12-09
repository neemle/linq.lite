// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>The call of a <see cref="SinkFunction"/> with one item: false when the enumeration is over.</summary>
public sealed record CallSink(LocalVar Function, Expr Item) : Expr;
