using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// ToArray of a wrapper: one array where no lambda is needed to count, else buffered; second source counted first.
internal static class WrappedToArray
{
    private const string Whole = "whole";
    private const string Rest = "rest";

    public static IEnumerable<CsStatement> Sized(ChainShape shape, TerminalExit exit)
    {
        if (shape.State!.HoldsOnlyCollections)
        {
            return WrappedTerminal.ToArray(shape, exit);
        }

        var part = WrapperPart.Of(shape.Plan, shape.TerminalIndex);
        var (counting, whole) = WrappedTerminal.Cheap(shape);
        CsStatement[] made =
        [
            .. counting,
            NodeFactory.Int(Whole, whole),
            .. WrappedTerminal.Made(shape, Cs.Id(Whole), exit),
            NodeFactory.Int(WrappedToList.At, Cs.Literal(0)),
        ];
        return made
            .Concat(part.IsWrapper ? Laid(shape, part) : Mapped(shape, part.Start))
            .Concat(exit.Answer(Cs.Id(shape.Accumulator)));
    }

    public static IEnumerable<CsStatement> Buffered(ChainShape shape, TerminalExit exit) =>
        EmptyOperand.Beside(shape, exit, Parted(shape, exit));

    private static IEnumerable<CsStatement> Parted(ChainShape shape, TerminalExit exit)
    {
        if (!CountsFirst(shape))
        {
            return WrappedToList.Buffered(shape, exit);
        }

        var segments = Segment.Of(shape.Plan).Where(segment => segment.Link != shape.TerminalIndex - 1);
        return OperandLast(
            shape,
            exit,
            builder => segments.SelectMany(segment => WrappedToList.Buffered(shape, segment, builder)));
    }

    public static IEnumerable<CsStatement> OperandLast(
        ChainShape shape,
        TerminalExit exit,
        Func<CsExpression, IEnumerable<CsStatement>> walked)
    {
        var last = shape.TerminalIndex - 1;
        var operand = Cs.Id(shape.Local(last));
        var rest = Cs.Id(Rest);
        var array = Cs.Id(shape.Accumulator);
        var at = Arithmetic.Difference(array.Member("Length"), rest);
        return BufferedCollection.Over(
                shape,
                walked,
                builder =>
                [
                    Cs.Local(
                        TypeSpelling.ArrayOf(shape.ReadElement),
                        shape.Accumulator,
                        builder.Member("ToArray").Call(rest)),
                    .. Shrunk(shape, last, array, at),
                    Cs.Statement(Copied(shape, last, operand, array, at)),
                    .. exit.Answer(array),
                ])
            .Prepend(NodeFactory.Int(Rest, WrappedTerminal.OperandLength(shape, last)));
    }

    private static IEnumerable<CsStatement> Shrunk(ChainShape shape, int link, CsExpression array, CsExpression at)
    {
        if (shape.Plan.Stages[link].OperandRoot != RootKind.List)
        {
            yield break;
        }

        var rest = Cs.Id(Rest);
        var shorter = Cs.Binary(CsOperator.NotEqual, WrappedTerminal.OperandLength(shape, link), rest);
        var cleared = ListBuilderNames.System("Array").Member("Clear").Call(array, at, rest);
        yield return Cs.If(shorter, Cs.Body(Cs.Statement(cleared)));
    }

    public static bool CountsFirst(ChainShape shape) =>
        shape.Emission == TerminalEmission.WrappedToArrayBuffered && shape.State!.Kind == UnitKind.Concat2;

    private static IEnumerable<CsStatement> Laid(ChainShape shape, WrapperPart part)
    {
        var ends = Enumerable.Range(part.Start, part.End - part.Start)
            .Where(link => shape.Plan.Stages[link].Operator == OperatorKind.Append)
            .ToList();
        var array = Cs.Id(shape.Accumulator);
        var laid = Segment.Of(shape.Plan).Where(segment => segment.Link is not { } link || !ends.Contains(link))
            .SelectMany(segment => Laid(shape, segment));
        return laid.Concat(ends.Select((link, order) =>
        {
            var at = Arithmetic.Difference(array.Member("Length"), Cs.Literal(ends.Count - order));
            return Cs.Statement(Cs.Assign(NodeFactory.Index(array, at), Cs.Id(shape.Local(link))));
        }));
    }

    private static IEnumerable<CsStatement> Laid(ChainShape shape, Segment segment)
    {
        var array = Cs.Id(shape.Accumulator);
        var at = Cs.Id(WrappedToList.At);
        if (segment.Link is { } link && shape.IsSequence(link) && !shape.RunsLambdas)
        {
            var length = WrappedTerminal.OperandLength(shape, link);
            return
            [
                Cs.Statement(Copied(shape, link, Cs.Id(shape.Local(link)), array, at)),
                Cs.Statement(Cs.Assign(at, Arithmetic.Sum(at, length))),
            ];
        }

        if (WindowCopy.Wrapped(shape, segment))
        {
            var past = Cs.Statement(Cs.Assign(at, Arithmetic.Sum(at, Cs.Id(WindowTerminal.Count))));
            var followed = shape.State!.Kind is UnitKind.Concat2 or UnitKind.ConcatN;
            return WindowCopy.IntoArray(shape, array, at).Concat(followed ? new[] { past } : []);
        }

        return SegmentWalk.Of(shape, segment, shape.Stages, false, current =>
        [
            Cs.Statement(Cs.Assign(NodeFactory.Index(array, at), Cs.Id(current))),
            Cs.Statement(Arithmetic.Next(at)),
        ]);
    }

    private static CsExpression Copied(
        ChainShape shape,
        int link,
        CsExpression operand,
        CsExpression array,
        CsExpression at) => shape.IsGeneratedOperand(link)
        ? operand.Member(RootItems.CopyTo).Call(array.Member("AsSpan").Call(at))
        : operand.Member("CopyTo").Call(array, at);

    private static IEnumerable<CsStatement> Mapped(ChainShape shape, int run)
    {
        var span = Cs.Generic("global::System.Span", shape.Element(shape.TerminalIndex));
        return Segment.Of(shape.Plan)
            .SelectMany(segment => SegmentWalk.Of(
                shape, segment, run, false, current => WrappedToList.Placed(shape, run, current)))
            .Prepend(Cs.Local(span, WrappedToList.Span, NodeFactory.New(span, Cs.Id(shape.Accumulator))));
    }
}
