// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`enumerator.Dispose()` of an `IEnumerator&lt;T&gt;` local (the `using` of SequenceEqual.cs, written as the finally it stands for).</summary>
public sealed record DisposeEnumerator(LocalVar Enumerator) : Stmt;
