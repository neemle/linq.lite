// Part of the statement language of docs/design-stage-composition.md, 3.3.
using System.Collections.Immutable;

namespace Neemle.LinqLite.Core.Code;

/// <summary>A loop with its own condition, which a guarded loop over a source cannot express (the index loops of the BCL answers: from the end of an array, over a live count). It is a level of the program like <see cref="EnumerateLoop"/>: edges name it and the emitter derives the jumps.</summary>
public sealed record WhileLoop(LevelId Level, Expr Condition, ImmutableArray<Stmt> Body) : Stmt;
