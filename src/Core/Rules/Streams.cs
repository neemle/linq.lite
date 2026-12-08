// The BCL rules of docs/design-stage-composition.md, 3 to 5, written against v10.0.0 System.Linq (MIT, (c) .NET Foundation and Contributors; see THIRD-PARTY-NOTICES.md).
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Core.Rules;

/// <summary>How an answer reads the list behind a List class: as a span, without a version check, as the BCL's answers do, or through the struct enumerator, as `MoveNext` and `Contains` do.</summary>
internal enum ListAccess { Span, Enumerator }

/// <summary>
/// The streaming body of a node (its `MoveNext`, or the loop an answer writes over its source) as a producer of the program language (3.3): the leaf read the way the class reads it, then the steps of the node in the order the BCL runs them, the
/// predicates first and the selectors after. A node over another iterator reads that iterator's stream.
/// </summary>
internal static class Streams
{
    /// <summary>The producer of the node and the statements that must come before the loop (the span of a List).</summary>
    internal static (Producer Producer, List<Stmt> Prologue) Of(AnswerContext c, IterNode node, ListAccess access, bool selectors = true)
    {
        var prologue = new List<Stmt>();
        if (node.IsAppendPrepend) return (AppendPrepend(c, node), prologue);
        if (node.IsDefaultIfEmpty) return (DefaultIfEmpty(c, node), prologue);
        var producer = node.Inner != null ? Of(c, node.Inner, ListAccess.Enumerator).Producer : Leaf(c, node, access, prologue);
        foreach (var predicate in node.Predicates) producer = new Pipe(producer, new Filter(predicate.Id));
        if (selectors)
            foreach (var selector in node.Selectors) producer = new Pipe(producer, new Map(selector.Id, AnswerContext.T(selector.Output)));
        return (producer, prologue);
    }

    // AppendPrepend.cs MoveNext: the prepended values, the items of the sequence it wraps through its enumerator, the appended values.
    private static Producer AppendPrepend(AnswerContext c, IterNode node)
    {
        Producer inner;
        if (node.Inner != null) inner = Of(c, node.Inner, ListAccess.Enumerator).Producer;
        else
        {
            var kind = node.Leaf switch { ArraySource => SourceKind.Array, ListSource => SourceKind.List, _ => SourceKind.Sequence };
            inner = new Enumerate(c.SourceRef, kind, AnswerContext.T(node.Input));
        }
        Expr ValueOf(ValueSlot slot) => c.OperatorValue(slot);
        return new Phases([.. node.Prepended.Select(ValueOf)], inner, [.. node.Appended.Select(ValueOf)], AnswerContext.T(node.Output));
    }

    // DefaultIfEmpty.cs MoveNext: the items of the sequence it wraps through its enumerator, or the one default item when it has none.
    private static Producer DefaultIfEmpty(AnswerContext c, IterNode node)
    {
        Producer inner;
        if (node.Inner != null) inner = Of(c, node.Inner, ListAccess.Enumerator).Producer;
        else
        {
            var kind = node.Leaf switch { ArraySource => SourceKind.Array, ListSource => SourceKind.List, _ => SourceKind.Sequence };
            inner = new Enumerate(c.SourceRef, kind, AnswerContext.T(node.Input));
        }
        return new OrDefault(inner, DefaultValue(c, node), AnswerContext.T(node.Output));
    }

    /// <summary>The default item of a DefaultIfEmpty: the value of the call, or the default of the element type.</summary>
    internal static Expr DefaultValue(AnswerContext c, IterNode node) => node.Default == null ? new DefaultItem(AnswerContext.T(node.Output)) : c.OperatorValue(node.Default);

    private static Producer Leaf(AnswerContext c, IterNode node, ListAccess access, List<Stmt> prologue)
    {
        var element = AnswerContext.T(node.Input);
        if (node.IsArray) return new Enumerate(c.SourceRef, SourceKind.Array, element);
        if (!node.IsList) return new Enumerate(c.SourceRef, SourceKind.Sequence, element);
        if (access == ListAccess.Enumerator) return new Enumerate(c.SourceRef, SourceKind.List, element);
        var span = c.Builder.NewLocal("span", new TypeRef(RuntimeNames.SpanOf(node.Input.Display)));
        prologue.Add(c.Builder.DeclareLocal(span, new ListAsSpan(c.SourceRef, element)));
        return new Enumerate(new LocalRef(span), SourceKind.Array, element);
    }

    /// <summary>The fold of a stream with a consumer, behind the statements the stream needs first.</summary>
    internal static Folded Fold(AnswerContext c, IterNode node, ListAccess access, Consumer consumer, bool selectors = true, SlotId? filter = null, bool negate = false, LambdaSlot? map = null)
    {
        var (producer, prologue) = Of(c, node, access, selectors);
        if (map != null) producer = new Pipe(producer, new Map(map.Id, AnswerContext.T(map.Output)));
        if (filter is { } slot) producer = new Pipe(producer, new Filter(slot, negate));
        var folded = ProducerFold.Fold(c.Builder, producer, consumer);
        return new Folded([.. prologue, .. folded.Body], folded.Returns);
    }
}
