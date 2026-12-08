// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`((IEnumerable&lt;T&gt;)source).GetEnumerator()`: an enumerator taken by hand, for the one terminal (SequenceEqual) that walks two sequences together.</summary>
public sealed record GetEnumeratorOf(Expr Source, TypeRef Element) : Expr;
