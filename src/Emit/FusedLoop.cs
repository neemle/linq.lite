using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A walk over the parts of a wrapper declares the counters itself, ahead of its first part.
internal static class FusedLoop
{
    public const string Item = "item";

    public const string Enumerator = "enumerator";
    public const string Size = "size";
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
        if (shape.IsStaged)
        {
            return StagedRange.Between(shape, start, discardLast, body);
        }

        var current = start;
        var end = stages.End.Value;
        for (var stage = First(shape, stages.Start.Value); stage < end; stage++)
        {
            body.AddRange(SkipTakeLoop.Stage(shape, stage));
            var discard = discardLast && !Reads(shape, stage + 1, end);
            current = StageForms.Of(shape.Plan.Stages[stage].Operator).Step(shape, stage, current, discard, body);
        }

        return current;
    }

    private static bool Reads(ChainShape shape, int from, int end) => Enumerable.Range(from, end - from)
        .Any(stage => shape.IsDelegate(stage) || shape.Form(stage) == RangeForm.HoldsBack
            || OperatorTraits.Later(shape.Plan.Stages[stage].Operator));

    public static string Linked(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body)
    {
        if (!shape.IsDelegate(stage))
        {
            return current;
        }

        var inlined = shape.Plan.Stages[stage].Inline;
        var call = inlined is null ? Called(shape, stage, current, body) : Inlined(inlined, current, body);
        if (OperatorTraits.Filters(shape.Plan.Stages[stage].Operator))
        {
            body.Add(Cs.If(Cs.Unary(CsOperator.Not, call), Cs.Body(Cs.Continue())));
        }
        else if (discard && inlined is null)
        {
            body.Add(Cs.Statement(call));
        }
        else
        {
            var made = "value" + stage;
            body.Add(Cs.Local(shape.Element(stage + 1), made, call));
            current = discard ? current : made;
        }

        return current;
    }

    public static IEnumerable<CsStatement> Over(
        ChainShape shape,
        List<CsStatement> body,
        Func<int, CsStatement?>? whole = null,
        CsStatement? ending = null) => shape.IsStaged ? StagedRange.Over(shape, body)
        : shape.Opened ? Counted(shape).Concat(WrappedLoop.Over(shape, body, whole))
        : RangeRing.Over(shape, body, ending);

    private static int First(ChainShape shape, int start) => shape.Fed is { } fed && start <= fed ? fed + 1 : start;

    public static IEnumerable<CsStatement> Counted(ChainShape shape) =>
        StageForms.Locals(shape, (shape.Fed ?? -1) + 1).Concat(SkipTakeLoop.Counters(shape));

    public static IEnumerable<CsStatement> Sourced(
        ChainShape shape,
        List<CsStatement> body,
        CsStatement? ending)
    {
        var (loop, after) = LoopScopes.Closed(body);
        CsStatement[] walk = [.. OverRoot(shape, loop, ending), .. after];
        var declared = !(shape.SkipsAWrapper && shape.AsksParts);
        var locals = declared ? StageForms.Locals(shape, (shape.Fed ?? -1) + 1).ToList() : [];
        var counters = declared ? SkipTakeLoop.Counters(shape) : [];
        if (!ZipForm.HoldsCursors(locals))
        {
            return RightJoinForm.Walked(shape, [.. RangeBounds.AtThePull(shape), .. locals, .. counters, .. walk]);
        }

        var first = ZipForm.LeadsList(shape) && walk[0].Text == Enumerator ? 1 : 0;
        return
        [
            .. RangeBounds.AtThePull(shape),
            .. counters,
            .. walk.Take(first),
            .. ZipForm.Disposed(locals, [.. walk.Skip(first)]),
        ];
    }

    public static IEnumerable<CsStatement> OverRoot(
        ChainShape shape,
        List<CsStatement> body,
        CsStatement? ending = null)
    {
        if (shape.Segmented)
        {
            return WrappedWalk.Over(shape, body);
        }

        var left = SkipTakeLoop.Left(shape);
        return ChunkForm.Drives(shape) && shape.Plan.Root == RootKind.Array ? ChunkForm.OverArray(shape, body)
            : ChunkForm.Drives(shape) ? ChunkForm.OverList(shape, body)
            : shape.WalksWindow ? WindowLoop.Over(shape, left, body)
            : shape.WalksCollection ? CollectionLoop.Over(shape, left, body, ending)
            : left is null ? Walked(shape, body)
            : SkipTakeLoop.Over(shape, left, body);
    }

    // A copy of the element under the name the body reads, as the parameter of the lambda is one.
    private static CsExpression Inlined(InlinedLambda lambda, string current, List<CsStatement> body)
    {
        body.Add(Cs.Var(lambda.Parameter, Cs.Id(current)));
        return Cs.RawExpression("(" + lambda.Body + ")");
    }

    private static CsExpression Called(ChainShape shape, int stage, string current, List<CsStatement> body)
    {
        var lambda = Cs.Id(shape.Local(stage));
        if (!OperatorTraits.Indexed(shape.Plan.Stages[stage].Operator))
        {
            return lambda.Call(Cs.Id(current));
        }

        var index = shape.Stepped ? SteppedForm.Counter(stage) : Cs.Id(Index + stage);
        var next = NodeFactory.Checked(Cs.Binary(CsOperator.Add, index, Cs.Literal(1)));
        body.Add(Cs.Statement(Cs.Assign(index, next)));
        return lambda.Call(Cs.Id(current), index);
    }

    public static CsStatement[] ByEnumerator(ChainShape shape, CsExpression? left, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        return shape.Upstream is not null
            ? [Pulling(shape, items, left, body)]
            : [Cs.Var(Enumerator, items.Member("GetEnumerator").Call()), Enumerated(shape, left, body)];
    }

    public static CsStatement Enumerated(ChainShape shape, CsExpression? left, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var enumerator = Cs.Id(Enumerator);
        var more = Limited(left, enumerator.Member("MoveNext").Call());
        var read = Cs.Local(shape.Element(0), Item, enumerator.Member("Current"));
        CsStatement[] Stepped(List<CsStatement> walked) =>
            ReadOnce.Stepping(read, walked, shape.SkipTakeGroups.Any());
        if (OnlySteps(shape))
        {
            var stepped = Cs.While(more, Cs.Body([.. body]));
            return Nests(shape) is { } nests
                ? Cs.If(nests, Cs.Body(Cs.While(more, Cs.Body(Stepped(body)))), Cs.Block(stepped))
                : stepped;
        }

        return FirstElement.Loops(more, body, Stepped) is { } phases
            ? Cs.Block([.. phases])
            : Cs.While(more, Cs.Body(Stepped(body)));
    }

    private static bool OnlySteps(ChainShape shape) => shape.Plan.Terminal.Kind switch
    {
        TerminalKind.Count => shape.Plan.Opening is null
            && shape.Plan.Stages.All(stage => stage.ArgumentKind == ArgumentKind.Count),
        TerminalKind.LongCount => shape.Plan.Stages.Length == 0,
        _ => false,
    };

    private static CsExpression? Nests(ChainShape shape) => shape.SkipTakeGroups.FirstOrDefault(group =>
        !group.Window && group.Links.SkipWhile(link => !shape.Cuts(link, OperatorKind.Skip))
            .Any(link => shape.Cuts(link, OperatorKind.Take))) is { } skipped
        ? Cs.Binary(CsOperator.GreaterThan, Cs.Id(skipped.Named(SkipTakeBounds.Upper)), Cs.Literal(int.MaxValue))
        : null;

    public static CsStatement Pulling(ChainShape shape, CsExpression part, CsExpression? left, List<CsStatement> body)
    {
        var pulled = SteppedForm.Pulled(part, SteppedForm.EndOf(part), shape.Element(0), Item);
        return Cs.While(left ?? Cs.Literal(true), Cs.Body([.. pulled, .. body]));
    }

    public static CsExpression Limited(CsExpression? left, CsExpression next) =>
        left is null ? next : Cs.Binary(CsOperator.AndAlso, left, next);

    private static CsStatement[] Walked(ChainShape shape, List<CsStatement> body) =>
        shape.ReadsByIndex ? ByIndex(shape, body)
        : shape.Upstream is not null || (shape.Plan.Root == RootKind.List && !shape.IteratesSpan)
            ? ByEnumerator(shape, null, body)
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
        var taken = Read(shape, Arithmetic.Taken(position));
        if (FirstElement.Loops(more, body, walk => ZipForm.Read(taken, walk)) is { } phases)
        {
            return Cs.Block([NodeFactory.Int(Position, Cs.Literal(0)), .. phases]);
        }

        var step = new Values<CsExpression>([Arithmetic.Next(position)]);
        var walked = Cs.Body(ZipForm.Read(Read(shape, position), body));
        return Cs.For(NodeFactory.Counter(Position, Cs.Literal(0)), more, step, walked);
    }

    private static CsStatement Read(ChainShape shape, CsExpression position) =>
        Cs.Local(shape.Element(0), Item, NodeFactory.Index(Cs.Id(ChainShape.ItemsName), position));

    private static bool EndsAtTheFirst(List<CsStatement> body) =>
        body[^1].Kind == StatementKind.Return && !body.Any(GoesOn);

    private static bool GoesOn(CsNode node) =>
        node is CsStatement { Kind: StatementKind.Continue or StatementKind.Break } || node.Children.Any(GoesOn);
}
