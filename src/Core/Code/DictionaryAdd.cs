// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>`dictionary.Add(key, value)` of a `Dictionary&lt;TKey, TValue&gt;` local: a null key or a key already present throws.</summary>
public sealed record DictionaryAdd(LocalVar Dictionary, Expr Key, Expr Value) : Stmt;
