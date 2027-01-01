using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// ElementAt over a System.Index: the int form's body behind a known count, else the last elements wait in a queue.
internal static class IndexValueTerminal
{
    public const string Wanted = "wanted";

    public const string Listed = "walkedList";

    private const string Queue = "queue";

    public static IEnumerable<CsStatement> Statements(
        ChainShape shape,
        TerminalExit exit,
        Func<ChainShape, TerminalExit, IEnumerable<CsStatement>> positioned)
    {
        var index = Cs.Id(shape.Plan.Terminal.Arguments[0].Name);
        var declared = NodeFactory.Int(Wanted, index.Member("Value"));
        var fromEnd = index.Member("IsFromEnd");
        var counted = Defaulted(shape) is { } link ? Counted(shape, link)
            : CheapCount.Known(shape) ? Counted(shape)
            : null;
        if (counted is null && PassesAnEmptyArray(shape))
        {
            counted = EmptyOrHeld(shape, exit);
        }

        return counted is not null
            ? [declared, Cs.If(fromEnd, Cs.Body([.. counted])), Cs.Block([.. positioned(shape, exit)])]
            :
            [
                Cs.If(
                    fromEnd,
                    Cs.Body([declared, .. Held(shape, exit)]),
                    Cs.Block([declared, .. positioned(shape, exit)])),
            ];
    }

    // Where, Select, Skip and Take hand an empty array on as it is, and behind one the iterator is counted.
    private static bool PassesAnEmptyArray(ChainShape shape) =>
        shape.Plan.Root == RootKind.Array && Iterated(shape) is { } link
        && shape.Plan.Stages.Take(link).All(stage => stage.Operator is OperatorKind.Where or OperatorKind.Select
            or OperatorKind.Skip or OperatorKind.Take);

    // Held ends in an answer on every path, so what follows it runs only over the empty array.
    private static IEnumerable<CsStatement> EmptyOrHeld(ChainShape shape, TerminalExit exit)
    {
        var length = Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember);
        var filled = Cs.Binary(CsOperator.NotEqual, length, Cs.Literal(0));
        var wanted = Cs.Id(Wanted);
        yield return Cs.If(filled, Cs.Body([.. Held(shape, exit)]));
        var position = NodeFactory.Unchecked(Cs.Binary(CsOperator.Subtract, Cs.Literal(1), wanted));
        yield return Cs.Statement(Cs.Assign(wanted, position));
    }

    private static IEnumerable<CsStatement> Counted(ChainShape shape)
    {
        var (counting, whole) = CheapCount.Of(shape);
        var wanted = Cs.Id(Wanted);
        var position = NodeFactory.Unchecked(Cs.Binary(CsOperator.Subtract, whole, wanted));
        return counting.Append(Cs.Statement(Cs.Assign(wanted, position)));
    }

    // DefaultIfEmpty's iterator, and a Select over it, is counted where its source is: one where that is none.
    private static int? Defaulted(ChainShape shape) =>
        Iterated(shape) is { } link && shape.StateAt(link) is { CheapCount: true } ? link : null;

    // The DefaultIfEmpty that only Selects follow.
    private static int? Iterated(ChainShape shape)
    {
        var link = shape.Plan.Stages.Length - 1;
        while (link >= 0 && shape.Plan.Stages[link].Operator == OperatorKind.Select)
        {
            link--;
        }

        return !shape.Compact && link >= 0
            && shape.Plan.Stages[link].Operator is OperatorKind.DefaultIfEmpty or OperatorKind.DefaultIfEmptyValue
            ? link
            : null;
    }

    private static IEnumerable<CsStatement> Counted(ChainShape shape, int link)
    {
        var (counting, whole) = CheapCount.Of(shape.Before(link, TerminalKind.Count));
        var wanted = Cs.Id(Wanted);
        var none = Cs.Binary(CsOperator.Equal, whole, Cs.Literal(0));
        var length = NodeFactory.Conditional(none, Cs.Literal(1), whole);
        var position = NodeFactory.Unchecked(Cs.Binary(CsOperator.Subtract, length, wanted));
        return counting.Append(Cs.Statement(Cs.Assign(wanted, position)));
    }

    private static IEnumerable<CsStatement> Held(ChainShape shape, TerminalExit exit)
    {
        var queue = Cs.Id(Queue);
        var type = Cs.Generic("global::System.Collections.Generic.Queue", shape.Element(shape.TerminalIndex));
        var any = Cs.Binary(CsOperator.NotEqual, queue, Cs.Literal(null));
        var full = Cs.Binary(CsOperator.Equal, queue.Member("Count"), Cs.Id(Wanted));
        CsStatement[] scan =
        [
            Cs.Local(Cs.Nullable(type), Queue, Cs.Literal(null)),
            .. Scanned(shape.MayEnumerateFromEnd && shape.IteratesSpan ? shape.ByTheList(Listed) : shape,
                current => Kept(type, current)),
            Cs.If(
                Cs.Binary(CsOperator.AndAlso, any, full),
                Cs.Body([.. exit.Answer(queue.Member("Dequeue").Call())])),
        ];
        var positive = Cs.Binary(CsOperator.GreaterThan, Cs.Id(Wanted), Cs.Literal(0));
        var walked = exit.Missing.Prepend(Cs.If(positive, Cs.Body(scan)));
        return SkippedWrapper.Asks(shape)
            ? walked.Prepend(DeadSkip.Items(shape, Cs.Id(DeadSkip.Root)))
            : walked;
    }

    private static CsStatement[] Kept(CsType type, string current)
    {
        var queue = Cs.Id(Queue);
        var none = Cs.Binary(CsOperator.Equal, queue, Cs.Literal(null));
        var full = Cs.Binary(CsOperator.Equal, queue.Member("Count"), Cs.Id(Wanted));
        var dropped = Cs.If(full, Cs.Body(Cs.Statement(queue.Member("Dequeue").Call())));
        return
        [
            Cs.If(none, Cs.Body(Cs.Statement(Cs.Assign(queue, NodeFactory.New(type)))), Cs.Block([dropped])),
            Cs.Statement(queue.Member("Enqueue").Call(Cs.Id(current))),
        ];
    }

    private static IEnumerable<CsStatement> Scanned(ChainShape shape, Func<string, IEnumerable<CsStatement>> use)
    {
        IEnumerable<CsStatement> Over(ChainShape walked) =>
            SegmentWalk.Over(walked, shape.TerminalIndex, false, use);
        return shape.Emission is TerminalEmission.WrappedElementAt or TerminalEmission.WrappedElementAtOrDefault
            ? PartWalk.Enumerated(shape, shape.TerminalIndex, Over).Statements
            : Over(shape);
    }
}
