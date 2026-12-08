// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>A streaming body (the `MoveNext` of an iterator chain) as a value: a leaf and the per-item steps over it. The fold turns it, with a consumer, into statements.</summary>
public abstract record Producer;
