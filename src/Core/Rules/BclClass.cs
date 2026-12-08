// The BCL rules of docs/design-stage-composition.md, 3 to 5, written against v10.0.0 System.Linq (MIT, (c) .NET Foundation and Contributors; see THIRD-PARTY-NOTICES.md).
namespace Neemle.LinqLite.Core.Rules;

/// <summary>The BCL object a node of the chain stands for: the class that `Enumerable.X` would construct at run time (3.2). The names are the BCL's.</summary>
public enum BclClass
{
    ArrayWhereIterator, ListWhereIterator, IEnumerableWhereIterator,
    ArrayWhereSelectIterator, ListWhereSelectIterator, IEnumerableWhereSelectIterator,
    ArraySelectIterator, ListSelectIterator, IListSelectIterator, IEnumerableSelectIterator, IteratorSelectIterator,
    AppendPrepend1Iterator, AppendPrependNIterator, DefaultIfEmptyIterator,
}
