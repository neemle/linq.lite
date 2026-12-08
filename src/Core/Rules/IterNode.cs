// The BCL rules of docs/design-stage-composition.md, 3 to 5, written against v10.0.0 System.Linq (MIT, (c) .NET Foundation and Contributors; see THIRD-PARTY-NOTICES.md).
using System.Collections.Immutable;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Core.Rules;

/// <summary>
/// One BCL iterator of the resolved chain with the slots it holds (3.2). A class that reads its source directly (the array, list and IList classes) holds the plan source; a class over an enumerable holds either the plan source or, when the
/// source is another iterator of the chain (a Where after a Select), that iterator in <see cref="Inner"/>. The predicates and selectors are what `CombinePredicates` and `CombineSelectors` made of them: the calls nest inner first, which is the order the
/// BCL runs them.
/// </summary>
public sealed record IterNode(BclClass Class, ElementType Input, ElementType Output, ImmutableArray<LambdaSlot> Predicates, ImmutableArray<LambdaSlot> Selectors, Source Leaf, IterNode? Inner = null, ImmutableArray<ValueSlot> Prepended = default, ImmutableArray<ValueSlot> Appended = default, ValueSlot? Default = null)
{
    /// <summary>`AppendPrepend1Iterator` or `AppendPrependN`: the values of the call before and after the items of the sequence it wraps (<see cref="Inner"/>, or the source itself).</summary>
    public bool IsAppendPrepend => Class is BclClass.AppendPrepend1Iterator or BclClass.AppendPrependNIterator;

    /// <summary>`DefaultIfEmptyIterator`: the one item <see cref="Default"/> (null: the default of the type) when the sequence it wraps (<see cref="Inner"/>, or the source itself) has none.</summary>
    public bool IsDefaultIfEmpty => Class == BclClass.DefaultIfEmptyIterator;

    public bool HasPredicate => !Predicates.IsEmpty;

    public bool HasSelector => !Selectors.IsEmpty;

    /// <summary>The class reads an array by index.</summary>
    public bool IsArray => Class is BclClass.ArrayWhereIterator or BclClass.ArrayWhereSelectIterator or BclClass.ArraySelectIterator;

    /// <summary>The class reads a List, as a span for its answers and through its struct enumerator for its stream.</summary>
    public bool IsList => Class is BclClass.ListWhereIterator or BclClass.ListWhereSelectIterator or BclClass.ListSelectIterator;

    /// <summary>A class of the Select family: it selects and does not filter, and its answers are the ones of Select.SpeedOpt.cs.</summary>
    public bool IsSelectFamily => Class is BclClass.ArraySelectIterator or BclClass.ListSelectIterator or BclClass.IListSelectIterator or BclClass.IEnumerableSelectIterator or BclClass.IteratorSelectIterator;

    /// <summary>`IteratorSelectIterator`: a Select over an iterator that has no Select of its own (an AppendPrepend); it hands GetCount(true), TryGetFirst, TryGetLast and TryGetElementAt to that iterator (<see cref="Inner"/>).</summary>
    public bool IsSelectOverAppendPrepend => Class == BclClass.IteratorSelectIterator && Inner is { IsAppendPrepend: true };

    /// <summary>`IteratorSelectIterator` over a `DefaultIfEmptyIterator`: it hands the same questions to it.</summary>
    public bool IsSelectOverDefaultIfEmpty => Class == BclClass.IteratorSelectIterator && Inner is { IsDefaultIfEmpty: true };

    /// <summary>A Select over an iterator that has no Select of its own, which hands its questions to it: an AppendPrepend or a DefaultIfEmpty.</summary>
    public bool IsSelectOverIterator => Class == BclClass.IteratorSelectIterator;

    /// <summary>A class that reads its source by index with a count it can ask for: the Array, List and IList selects.</summary>
    public bool IsIndexedSelect => Class is BclClass.ArraySelectIterator or BclClass.ListSelectIterator or BclClass.IListSelectIterator;
}
