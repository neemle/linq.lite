using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class WrappedTerminal
{
    private const string Size = "size";
    private const string Part = "part";
    private const string Whole = "whole";
    private const string Span = "span";
    private const string Root = "root";
    private const string Later = "later";
    private const string Rest = "rest";

    public const int ItemsThatAlwaysFit = int.MaxValue - 0x7FFFFFC7;

    public static IEnumerable<CsStatement> Count(ChainShape shape, TerminalExit exit) =>
        exit.Answer(Total(shape, Length(shape), link => OperandLength(shape, link)));

    public static IEnumerable<CsStatement> CountOver(ChainShape shape, TerminalExit exit) =>
        Counted(shape, shape.TerminalIndex, exit);

    // Each object of the reference asks the one below: items its whole count, operands its cheap count if it has one.
    private static IEnumerable<CsStatement> Counted(ChainShape shape, int end, TerminalExit exit)
    {
        var part = WrapperPart.Of(shape.Plan, end);
        if (!part.IsWrapper)
        {
            var source = shape.Before(end, TerminalKind.Count);
            return part.Start > 0
                ? AccumulatingTerminal.Statements(source, exit)
                : TerminalBuilder.Answer(source, exit);
        }

        if (part.HoldsItems)
        {
            return Counted(shape, part.Start, exit with { Answer = held => exit.Answer(Grown(shape, part, held)) });
        }

        if (shape.StateAt(part.Start).CheapCount)
        {
            var (counting, whole) = Cheap(shape.Before(end, TerminalKind.Count));
            return counting.Concat(exit.Answer(whole));
        }

        var later = Later + part.Start;
        var heads = Enumerable.Range(part.Start + 1, end - part.Start - 1).Reverse()
            .Select(link => OperandLength(shape, link)).ToList();
        CsStatement[] first = heads.Count == 0 ? [] : [Cs.Var(later, NodeFactory.Checked(Sum(heads)))];
        CsExpression[] before = heads.Count == 0 ? [] : [Cs.Id(later)];
        var second = OperandLength(shape, part.Start);
        return first.Concat(Counted(shape, part.Start, exit with
        {
            Answer = held => exit.Answer(NodeFactory.Checked(Sum([.. before, held, second]))),
        }));
    }

    // What the class answers without a lambda: the length of its root or window, and the parts around it.
    public static (IEnumerable<CsStatement> Counting, CsExpression Whole) Cheap(ChainShape shape)
    {
        var held = shape.WalksWindow ? Cs.Id(WindowTerminal.Count) : Length(shape);
        return (
            shape.WalksWindow ? WindowTerminal.Counting(shape) : [],
            Total(shape, held, link => OperandLength(shape, link)));
    }

    private static CsExpression Grown(ChainShape shape, WrapperPart part, CsExpression held)
    {
        var items = part.End - part.Start;
        return shape.Plan.Stages.Take(part.Start).Any(stage => stage.ArgumentKind == ArgumentKind.Sequence)
            ? NodeFactory.Checked(Cs.Binary(CsOperator.Add, held, Cs.Literal(items)))
            : More(held, items, items > ItemsThatAlwaysFit && ForeignList.ChecksItemCounts(shape));
    }

    private static CsExpression Sum(IEnumerable<CsExpression> parts) =>
        parts.Aggregate((sum, part) => Cs.Binary(CsOperator.Add, sum, part));

    public static IEnumerable<CsStatement> ToList(ChainShape shape, TerminalExit exit)
    {
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var list = Cs.Id(shape.Accumulator);
        var whole = Cs.Id(Whole);
        var segments = Segment.Of(shape.Plan);
        yield return Cs.Var(Size, Length(shape));
        foreach (var link in Operands(shape, segments))
        {
            yield return Cs.Var(Size + link, OperandLength(shape, link));
        }

        yield return Cs.Var(Whole, Total(shape, Cs.Id(Size), link => Cs.Id(Size + link)));
        yield return Cs.Local(type, shape.Accumulator, NodeFactory.New(type, whole));
        yield return Cs.Statement(ToListNames.Marshal("SetCount").Call(list, whole));
        yield return Cs.Var(Span, ToListNames.Marshal("AsSpan").Call(list));
        foreach (var statement in Sources(shape, segments).Concat(Filled(shape, segments)))
        {
            yield return statement;
        }

        foreach (var statement in exit.Answer(list))
        {
            yield return statement;
        }
    }

    public static IEnumerable<CsStatement> ToArray(ChainShape shape, TerminalExit exit)
    {
        var segments = Segment.Of(shape.Plan);
        yield return Cs.Var(Size, Length(shape));
        foreach (var link in Operands(shape, segments))
        {
            yield return Cs.Var(Size + link, OperandLength(shape, link));
        }

        yield return Cs.Var(Whole, Total(shape, Cs.Id(Size), link => Cs.Id(Size + link)));
        foreach (var statement in Made(shape, Cs.Id(Whole), exit)
            .Append(Cs.Var(Span, NodeFactory.New(SpanOf(shape), Cs.Id(shape.Accumulator))))
            .Concat(Sources(shape, segments))
            .Concat(Filled(shape, segments))
            .Concat(exit.Answer(Cs.Id(shape.Accumulator))))
        {
            yield return statement;
        }
    }

    // Only the reference's class of several operands, and a select over a counted source, hand out the empty array.
    public static IEnumerable<CsStatement> Made(ChainShape shape, CsExpression whole, TerminalExit exit)
    {
        var part = WrapperPart.Of(shape.Plan, shape.TerminalIndex);
        if (!part.IsWrapper || (!part.HoldsItems && part.End - part.Start > 1))
        {
            yield return Cs.If(
                Cs.Binary(CsOperator.Equal, whole, Cs.Literal(0)),
                Cs.Body([.. exit.Answer(EmptyArray.Result(shape, shape.TerminalIndex - 1))]));
        }

        var array = NodeFactory.NewArray(shape.Element(shape.TerminalIndex), whole);
        yield return Cs.Local(TypeText.Parse(shape.Plan.Terminal.ResultType), shape.Accumulator, array);
    }

    // The parts after the last lambda: read now, as the reference reads them, and copied behind what is buffered.
    public static IEnumerable<CsStatement> Finished(
        ChainShape shape,
        IReadOnlyList<Segment> segments,
        CsExpression builder,
        TerminalExit exit)
    {
        var result = Cs.Id(shape.Accumulator);
        var rest = Cs.Id(Rest);
        var operands = Operands(shape, segments).ToList();
        foreach (var link in operands)
        {
            yield return Cs.Var(Size + link, OperandLength(shape, link));
        }

        var lengths = operands.Select(link => (CsExpression)Cs.Id(Size + link));
        var items = segments.Count - operands.Count;
        yield return Cs.Var(Rest, NodeFactory.Checked(Sum(items == 0 ? lengths : lengths.Append(Cs.Literal(items)))));
        var method = TerminalForms.Method(shape.Plan.Terminal.Kind);
        yield return Cs.Var(shape.Accumulator, builder.Member(method).Call(rest));
        yield return Cs.Var(Span, Behind(shape, result, rest));
        foreach (var statement in Sources(shape, segments).Concat(Filled(shape, segments)).Concat(exit.Answer(result)))
        {
            yield return statement;
        }
    }

    private static CsExpression Behind(ChainShape shape, CsExpression result, CsExpression rest) =>
        shape.Plan.Terminal.Kind == TerminalKind.ToArray
            ? NodeFactory.New(
                SpanOf(shape), result, Cs.Binary(CsOperator.Subtract, result.Member("Length"), rest), rest)
            : ToListNames.Marshal("AsSpan").Call(result).Member("Slice")
                .Call(Cs.Binary(CsOperator.Subtract, result.Member("Count"), rest));

    private static CsType SpanOf(ChainShape shape) =>
        Cs.Generic("global::System.Span", shape.Element(shape.TerminalIndex));

    // A read-only span takes a covariant array, which a span refuses.
    private static IEnumerable<CsStatement> Sources(ChainShape shape, IReadOnlyList<Segment> segments)
    {
        var readOnly = Cs.Generic("global::System.ReadOnlySpan", shape.Element(shape.TerminalIndex));
        if (segments.Any(segment => segment.Link is null))
        {
            yield return Cs.Local(readOnly, Root, Cs.Id(ChainShape.ItemsName));
        }

        foreach (var link in Operands(shape, segments))
        {
            var operand = Cs.Id(shape.Local(link));
            var taken = shape.Plan.Stages[link].OperandRoot == RootKind.List
                ? ToListNames.Marshal("AsSpan").Call(operand)
                : operand;
            yield return Cs.Local(readOnly, Part + link, taken);
        }
    }

    private static IEnumerable<CsStatement> Filled(ChainShape shape, IReadOnlyList<Segment> segments)
    {
        var span = Cs.Id(Span);
        CsExpression? lengths = null;
        var items = 0;
        foreach (var segment in segments)
        {
            var position = At(lengths, items);
            if (segment.Link is { } item && !shape.IsSequence(item))
            {
                var place = NodeFactory.Index(span, position ?? Cs.Literal(0));
                yield return Cs.Statement(Cs.Assign(place, Cs.Id(shape.Local(item))));
                items++;
                continue;
            }

            var source = Cs.Id(segment.Link is { } link ? Part + link : Root);
            var target = position is null ? span : span.Member("Slice").Call(position);
            yield return Cs.Statement(source.Member("CopyTo").Call(target));
            var length = Cs.Id(segment.Link is { } operand ? Size + operand : Size);
            lengths = lengths is null ? length : Cs.Binary(CsOperator.Add, lengths, length);
        }
    }

    private static CsExpression? At(CsExpression? lengths, int items) =>
        items == 0 ? lengths
        : lengths is null ? Cs.Literal(items)
        : Cs.Binary(CsOperator.Add, lengths, Cs.Literal(items));

    public static CsExpression Total(ChainShape shape, CsExpression root, Func<int, CsExpression> operand)
    {
        var segments = Segment.Of(shape.Plan);
        var operands = Operands(shape, segments).ToList();
        var total = operands.Aggregate(root, (sum, link) => Cs.Binary(CsOperator.Add, sum, operand(link)));
        var items = segments.Count - operands.Count - 1;
        if (operands.Count + items == 0)
        {
            return total;
        }

        if (operands.Count == 0)
        {
            return More(total, items, items > ItemsThatAlwaysFit && ForeignList.ChecksItemCounts(shape));
        }

        return NodeFactory.Checked(items > 0 ? Cs.Binary(CsOperator.Add, total, Cs.Literal(items)) : total);
    }

    private static IEnumerable<int> Operands(ChainShape shape, IReadOnlyList<Segment> segments) =>
        segments.Where(segment => segment.Link is { } link && shape.IsSequence(link))
            .Select(segment => segment.Link!.Value);

    public static CsExpression Length(ChainShape shape) => shape.KeepsRoot
        ? DeadSkip.RootLength(shape)
        : Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember);

    public static CsExpression OperandLength(ChainShape shape, int link) => Cs.Id(shape.Local(link))
        .Member(shape.Plan.Stages[link].OperandRoot == RootKind.List ? "Count" : "Length");

    public static CsExpression More(CsExpression length, int items, bool overflows)
    {
        var sum = Cs.Binary(CsOperator.Add, length, Cs.Literal(items));
        return overflows ? NodeFactory.Checked(sum) : NodeFactory.Unchecked(sum);
    }
}
