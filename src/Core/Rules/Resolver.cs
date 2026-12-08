// Construction half of Where.cs and Select.cs, v10.0.0 (MIT, (c) .NET Foundation and Contributors; see THIRD-PARTY-NOTICES.md): which BCL class `Enumerable.Where` and `Enumerable.Select` construct for a source, and what the virtual `Where` and
// `Select` hooks of the iterator classes make of a second call.
using System.Collections.Immutable;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Core.Rules;

/// <summary>
/// Runs the construction half of each operator of a plan (3.2): the public `Enumerable.X` body, then the virtual hooks of the class it built. `Where` over a Where class combines the predicates (`CombinePredicates`), `Select` over a Select class combines the
/// selectors (`CombineSelectors`), `Select` over a Where class gives the WhereSelect class, and a Where over a Select class is an `IEnumerableWhereIterator` over it (Iterator.Where). An empty array is `[]` in the BCL for Where and Select; its answers
/// are the answers of zero items, which the rules write as such, so no form is kept for it.
/// </summary>
public static class Resolver
{
    public static Resolved Resolve(QueryPlan plan)
    {
        IterNode? node = null;
        var chain = new List<string>();
        foreach (var op in plan.Operators)
        {
            node = op switch
            {
                WhereOp where => Where(plan.Source, node, where.Predicate),
                SelectOp select => Select(plan.Source, node, select.Selector),
                AppendOp append => AppendPrepend(plan.Source, node, [], [append.Element]),
                PrependOp prepend => AppendPrepend(plan.Source, node, [prepend.Element], []),
                DefaultIfEmptyOp defaults => DefaultIfEmpty(plan.Source, node, defaults.Default),
                _ => throw new InvalidOperationException("the resolver has no construction rule for " + op),
            };
            chain.Add(node.Class.ToString());
        }
        return new Resolved(plan.Source, node, [.. chain]);
    }

    private static IterNode Where(Source source, IterNode? node, LambdaSlot predicate)
    {
        if (node == null) return new IterNode(WhereOver(source), source.Element, source.Element, [predicate], [], source);
        if (node.Class is BclClass.ArrayWhereIterator or BclClass.ListWhereIterator or BclClass.IEnumerableWhereIterator) return node with { Predicates = node.Predicates.Add(predicate) };
        return new IterNode(BclClass.IEnumerableWhereIterator, node.Output, node.Output, [predicate], [], source, node);
    }

    private static BclClass WhereOver(Source source) => source switch
    {
        ArraySource => BclClass.ArrayWhereIterator,
        ListSource => BclClass.ListWhereIterator,
        _ => BclClass.IEnumerableWhereIterator,
    };

    // AppendPrepend.cs: an Append or a Prepend on an AppendPrependIterator merges into it (a new head for the prepended items, the appended ones in call order), any other sequence is wrapped by an AppendPrepend1Iterator; two values make an AppendPrependN.
    private static IterNode AppendPrepend(Source source, IterNode? node, ImmutableArray<ValueSlot> prepend, ImmutableArray<ValueSlot> append)
    {
        var element = node?.Output ?? source.Element;
        var prepended = node is { IsAppendPrepend: true } ? prepend.AddRange(node.Prepended) : prepend;
        var appended = node is { IsAppendPrepend: true } ? node.Appended.AddRange(append) : append;
        var inner = node is { IsAppendPrepend: true } ? node.Inner : node;
        var count = prepended.Length + appended.Length;
        return new IterNode(count == 1 ? BclClass.AppendPrepend1Iterator : BclClass.AppendPrependNIterator, element, element, [], [], source, inner, prepended, appended);
    }

    // DefaultIfEmpty.cs: an iterator over the sequence in front, which gives its one default item when that has none. A non-empty array is returned as it is, which the ladders decide at run time (an array has no node of its own).
    private static IterNode DefaultIfEmpty(Source source, IterNode? node, ValueSlot? value) =>
        new IterNode(BclClass.DefaultIfEmptyIterator, node?.Output ?? source.Element, node?.Output ?? source.Element, [], [], source, node, [], [], value);

    private static IterNode Select(Source source, IterNode? node, LambdaSlot selector)
    {
        if (node is { IsAppendPrepend: true } or { IsDefaultIfEmpty: true }) return new IterNode(BclClass.IteratorSelectIterator, node.Output, selector.Output, [], [selector], source, node);
        if (node == null) return new IterNode(SelectOver(source), source.Element, selector.Output, [], [selector], source);
        if (node.IsSelectFamily || node.Class is BclClass.ArrayWhereSelectIterator or BclClass.ListWhereSelectIterator or BclClass.IEnumerableWhereSelectIterator)
            return node with { Selectors = node.Selectors.Add(selector), Output = selector.Output };
        return node with { Class = WhereSelectOf(node.Class), Selectors = [selector], Output = selector.Output };
    }

    private static BclClass SelectOver(Source source) => source switch
    {
        ArraySource => BclClass.ArraySelectIterator,
        ListSource => BclClass.ListSelectIterator,
        UserSealedIListSource => BclClass.IListSelectIterator,
        OpaqueSource { IsList: true } => BclClass.IListSelectIterator,
        _ => BclClass.IEnumerableSelectIterator,
    };

    private static BclClass WhereSelectOf(BclClass where) => where switch
    {
        BclClass.ArrayWhereIterator => BclClass.ArrayWhereSelectIterator,
        BclClass.ListWhereIterator => BclClass.ListWhereSelectIterator,
        _ => BclClass.IEnumerableWhereSelectIterator,
    };
}
