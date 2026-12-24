using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class FusedLoop
{
    public const string Item = "item";

    public const string Enumerator = "enumerator";

    private const string Size = "size";
    private const string Index = "index";
    private const string Position = "position";

    public static string Stages(ChainShape shape, bool discardLast, List<CsStatement> body) =>
        Between(shape, 0..shape.Stages, Item, discardLast, body);

    public static string Between(
        ChainShape shape,
        Range stages,
        string start,
        bool discardLast,
        List<CsStatement> body)
    {
        var current = start;
        var end = stages.End.Value;
        for (var stage = First(shape, stages.Start.Value); stage < end; stage++)
        {
            body.AddRange(SkipTakeLoop.Stage(shape, stage));
            if (!shape.IsDelegate(stage))
            {
                current = RangeRing.Behind(shape, stage, current, body);
                continue;
            }

            var call = Called(shape, stage, current, body);
            if (OperatorTraits.Filters(shape.Plan.Stages[stage].Operator))
            {
                body.Add(Cs.If(Cs.Unary(CsOperator.Not, call), Cs.Body(Cs.Continue())));
            }
            else if (discardLast && stage == end - 1)
            {
                body.Add(Cs.Statement(call));
            }
            else
            {
                current = "value" + stage;
                body.Add(Cs.Local(shape.Element(stage + 1), current, call));
            }
        }

        return current;
    }

    public static IEnumerable<CsStatement> Over(
        ChainShape shape,
        List<CsStatement> body,
        CsStatement? ending = null) => RangeRing.Over(shape, body, ending);

    public static IEnumerable<CsStatement> Counted(ChainShape shape) =>
        Indexes(shape).Concat(SkipTakeLoop.Counters(shape));

    private static int First(ChainShape shape, int start) => shape.Fed is { } fed && start <= fed ? fed + 1 : start;

    public static IEnumerable<CsStatement> Sourced(
        ChainShape shape,
        List<CsStatement> body,
        CsStatement? ending)
    {
        var left = SkipTakeLoop.Left(shape);
        // A walk over the parts of a wrapper declares the counters itself, ahead of its first part.
        var counted = shape.SkipsAWrapper ? [] : Counted(shape);
        return RangeBounds.AtThePull(shape).Concat(counted).Concat(
            shape.WalksWindow ? WindowLoop.Over(shape, left, body)
            : shape.WalksCollection ? CollectionLoop.Over(shape, left, body, ending)
            : left is null ? Walked(shape, body)
            : SkipTakeLoop.Over(shape, left, body));
    }

    private static CsExpression Called(ChainShape shape, int stage, string current, List<CsStatement> body)
    {
        var lambda = Cs.Id(shape.Local(stage));
        if (!OperatorTraits.Indexed(shape.Plan.Stages[stage].Operator))
        {
            return lambda.Call(Cs.Id(current));
        }

        var index = Cs.Id(Index + stage);
        var next = NodeFactory.Checked(Cs.Binary(CsOperator.Add, index, Cs.Literal(1)));
        body.Add(Cs.Statement(Cs.Assign(index, next)));
        return lambda.Call(Cs.Id(current), index);
    }

    private static IEnumerable<CsStatement> Indexes(ChainShape shape) => Enumerable.Range(0, shape.Stages)
        .Where(stage => stage > (shape.Fed ?? -1) && OperatorTraits.Indexed(shape.Plan.Stages[stage].Operator))
        .Select(stage => Cs.Local(Cs.Type("int"), Index + stage, Cs.Literal(-1)));

    public static CsStatement[] ByEnumerator(ChainShape shape, CsExpression? left, List<CsStatement> body) =>
    [
        Cs.Var(Enumerator, Cs.Id(ChainShape.ItemsName).Member("GetEnumerator").Call()),
        Enumerated(shape, left, body),
    ];

    public static CsStatement Enumerated(ChainShape shape, CsExpression? left, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var enumerator = Cs.Id(Enumerator);
        var read = Cs.Local(shape.Element(0), Item, enumerator.Member("Current"));
        var next = enumerator.Member("MoveNext").Call();
        var more = left is null ? next : Cs.Binary(CsOperator.AndAlso, left, next);
        return Cs.While(more, Cs.Body(ReadOnce.Stepping(read, body, shape.SkipTakeGroups.Any())));
    }

    // foreach copies the span and puts a try around the List<T> enumerator, where a returned element is one more local.
    private static CsStatement[] Walked(ChainShape shape, List<CsStatement> body) =>
        shape.ReadsByIndex ? ByIndex(shape, body)
        : shape.Plan.Root == RootKind.List && !shape.IteratesSpan ? ByEnumerator(shape, null, body)
        : [Each(shape, Cs.Id(ChainShape.ItemsName).Member("Length"), body)];

    private static CsStatement[] ByIndex(ChainShape shape, List<CsStatement> body)
    {
        var length = Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember);
        return [NodeFactory.Int(Size, length), Each(shape, Cs.Id(Size), body)];
    }

    private static CsStatement Each(ChainShape shape, CsExpression end, List<CsStatement> body)
    {
        var position = Cs.Id(Position);
        if (EndsAtTheFirst(body))
        {
            var held = Cs.Binary(CsOperator.GreaterThan, end, Cs.Literal(0));
            return Cs.If(held, Cs.Body(ReadOnce.Into(Read(shape, Cs.Literal(0)), body)));
        }

        var more = Cs.Binary(CsOperator.LessThan, position, end);
        var step = new Values<CsExpression>([Arithmetic.Next(position)]);
        var walked = Cs.Body(ReadOnce.Into(Read(shape, position), body));
        return Cs.For(NodeFactory.Counter(Position, Cs.Literal(0)), more, step, walked);
    }

    private static CsStatement Read(ChainShape shape, CsExpression position) =>
        Cs.Local(shape.Element(0), Item, NodeFactory.Index(Cs.Id(ChainShape.ItemsName), position));

    private static bool EndsAtTheFirst(List<CsStatement> body) =>
        body[^1].Kind == StatementKind.Return && !body.Any(GoesOn);

    private static bool GoesOn(CsNode node) =>
        node is CsStatement { Kind: StatementKind.Continue or StatementKind.Break } || node.Children.Any(GoesOn);
}
