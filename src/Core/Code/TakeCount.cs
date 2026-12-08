// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>Lets the first items through and ends the loop before the source is asked for another element (the guard of the loop). A count of zero or less never takes the enumerator.</summary>
public sealed record TakeCount(Expr Count) : PipeStep;
