// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>
/// `return true;` (the next item) or `return false;` (the enumeration is over) in the body of a
/// <see cref="SinkFunction"/>.
/// </summary>
public sealed record SinkReturn(bool Continue) : Stmt;
