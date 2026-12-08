// Part of the statement language of docs/design-stage-composition.md, 3.3.
using System.Collections.Immutable;

namespace Neemle.LinqLite.Core.Code;

/// <summary>The statements of <paramref name="Body"/>, and then, however they are left (a return, a jump, an exception), those of <paramref name="Finally"/>: the buffer of a builder goes back to the pool.</summary>
public sealed record TryFinally(ImmutableArray<Stmt> Body, ImmutableArray<Stmt> Finally) : Stmt;
