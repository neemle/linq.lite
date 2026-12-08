// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>
/// The loop over a source (3.3, `Enumerate`). An array is read by index, a List through its struct enumerator, anything else through the interface enumerator; the enumerator is taken when the loop starts and disposed when it
/// leaves. The guard is checked before each element is read: a Take that has taken its count ends the loop before the source is asked for another element.
/// </summary>
public sealed record EnumerateLoop(LevelId Level, LocalVar Item, Expr Source, SourceKind Kind, Expr? Guard, System.Collections.Immutable.ImmutableArray<Stmt> Body) : Stmt;
