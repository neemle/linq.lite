// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>Counts the items. The increment is checked as the BCL's enumerator paths are; the span paths of the predicate overloads count unchecked (Count.cs `Count(source, predicate)`).</summary>
public sealed record ConsumeCount(bool Checked = true) : Consumer;
