using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Take(Range): the tests at the link, the choice between the effective plans, the window counted at the first pull.
internal static class RangeBounds
{
    private const string ClassName = "RangeBounds";
    private const string IsEmpty = "IsEmpty";
    private const string EndsFromEnd = "EndsFromEnd";
    private const string Resolve = "Resolve";
    private const string Range = "range";
    private const string Length = "length";
    private const string Count = "count";
    private const string Start = "start";
    private const string End = "end";
    private const string First = "first";
    private const string Last = "last";
    private const string Past = "past";
    private const string Lower = WindowBounds.Min;
    private const string Upper = WindowBounds.Max;

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape)
    {
        if (shape.RangeLinks.Count == 0)
        {
            yield break;
        }

        var type = Cs.Document(Emitter.Version).Class(ClassName).Modifier("file").Static();
        yield return Resolving(FromEnd(Empty(type))).End().Build().Types[0];
    }

    public static IEnumerable<(OperatorKind Operator, CsExpression Count)> Steps(
        ChainShape shape,
        int link,
        CsExpression held) => shape.IsRange(link)
        ?
        [
            (OperatorKind.Take, held.Member("End").Member("Value")),
            (OperatorKind.Skip, held.Member("Start").Member("Value")),
        ]
        : [(shape.Plan.Stages[link].Operator, held)];

    public static CsStatement EmptyAtTheLink(string argument, IEnumerable<CsStatement> released) =>
        Cs.If(Called(IsEmpty, Cs.Id(argument)), Cs.Body([.. released]));

    public static CsStatement FromTheStart(string argument, IEnumerable<CsStatement> collapsing) =>
        Cs.If(Cs.Unary(CsOperator.Not, Called(EndsFromEnd, Cs.Id(argument))), Cs.Body([.. collapsing]));

    public static IEnumerable<CsStatement> Choosing(
        ChainShape shape,
        Func<ChainShape, IEnumerable<CsStatement>> answered) => Choosing(shape, shape.RangeLinks, answered);

    private static IEnumerable<CsStatement> Choosing(
        ChainShape shape,
        IReadOnlyList<int> links,
        Func<ChainShape, IEnumerable<CsStatement>> answered)
    {
        if (links.Count == 0)
        {
            return answered(shape);
        }

        CsStatement[] Answered(ChainShape plan) => [.. Choosing(plan, [.. links.Skip(1)], answered)];
        var link = links[0];
        var range = Cs.Id(shape.Local(link));
        var started = Cs.Block(Answered(shape));
        if (shape.CountedAt(link))
        {
            var counted = Cs.Body(Answered(shape.With(link, RangeForm.Counted)));
            return [Cs.If(Called(EndsFromEnd, range), counted, started)];
        }

        var held = Cs.If(
            range.Member("End").Member("IsFromEnd"),
            Cs.Body(Answered(shape.With(link, RangeForm.HoldsBack))),
            started);
        var kept = Cs.Body(Answered(shape.With(link, RangeForm.KeepsLast)));
        return [Cs.If(range.Member("Start").Member("IsFromEnd"), kept, Cs.Block(held))];
    }

    public static CsStatement[] Tested(
        ChainShape plan,
        int stage,
        int from,
        Func<int, CsExpression> held,
        Func<ChainShape, IEnumerable<CsStatement>> tested)
    {
        var ranges = plan.GroupOf(stage).Links.Where(link => link >= from && link < stage && plan.IsRange(link));
        if (ranges.Select(link => (int?)link).FirstOrDefault() is not { } range)
        {
            return [.. tested(plan)];
        }

        var started = Tested(plan, stage, range + 1, held, tested);
        var ended = Tested(plan.With(range, RangeForm.KeepsLast), stage, range + 1, held, tested);
        var fromEnd = Called(EndsFromEnd, held(range));
        return ended.Length == 0
            ? started.Length == 0 ? [] : [Cs.If(Cs.Unary(CsOperator.Not, fromEnd), Cs.Body(started))]
            : [Cs.If(fromEnd, Cs.Body(ended), Cs.Block(started))];
    }

    public static CsExpression FromEnd(CsExpression range) => Called(EndsFromEnd, range);

    // The bounds of a range from the end over a source with a count, inside the window folded so far.
    public static CsStatement Resolved(ChainShape shape, int range, IReadOnlyList<int> earlier) => Cs.Statement(Called(
        Resolve,
        Cs.Id(shape.Local(range)),
        Counted(shape, range, earlier),
        NodeFactory.Ref(Cs.Id(Lower)),
        NodeFactory.Ref(Cs.Id(Upper))));

    public static IEnumerable<CsStatement> AtThePull(ChainShape shape)
    {
        if (shape.Forms.Where(form => form.Value == RangeForm.Counted).Select(form => (int?)form.Key)
            .FirstOrDefault() is not { } link)
        {
            return [];
        }

        var earlier = shape.GroupOf(link).Links.Where(other => other < link).ToList();
        var bounds = WindowBounds.Fold(
            shape, earlier, other => Cs.Id(shape.Local(other)), DeadSkip.Length(shape));
        return bounds.Append(Resolved(shape, link, earlier));
    }

    private static CsExpression Counted(ChainShape shape, int range, IReadOnlyList<int> earlier)
    {
        var whole = WindowTerminal.Length(shape);
        var before = earlier.Count == 0 ? range : earlier[0];
        var mapped = Enumerable.Range(0, before).Any(stage => OperatorTraits.Maps(shape.Plan.Stages[stage].Operator));
        if (shape.Plan.Root == RootKind.Array || !mapped
            || earlier.Any(link => shape.Cuts(link, OperatorKind.Take)))
        {
            return whole;
        }

        var bare = DeadSkip.Held(shape).Member("Count");
        return earlier.Count == 0
            ? bare
            : NodeFactory.Conditional(Cs.Binary(CsOperator.Equal, Cs.Id(Lower), Cs.Literal(0)), bare, whole);
    }

    private static CsExpression Called(string method, params CsExpression[] arguments) =>
        Cs.Id(ClassName).Member(method).Call(arguments);

    private static MethodBuilder<TypeBuilder<FileBuilder>> Method(
        TypeBuilder<FileBuilder> type,
        string result,
        string name) =>
        type.Method(Cs.Type(result), name).Public().Static()
            .Attribute(SiteBuilder.Inlined())
            .Parameter(Cs.Type("global::System.Range"), Range);

    private static TypeBuilder<FileBuilder> Empty(TypeBuilder<FileBuilder> type)
    {
        var none = Cs.Binary(CsOperator.Equal, Value(Start), Cs.Literal(0));
        var crossed = Cs.Binary(CsOperator.GreaterThanOrEqual, Value(End), Value(Start));
        var behind = Cs.Binary(CsOperator.GreaterThanOrEqual, Value(Start), Value(End));
        return Method(type, "bool", IsEmpty)
            .Body(
            [
                .. Ends(),
                Cs.If(Reversed(Start), Cs.Body(
                    Cs.If(none, Cs.Body(Cs.Return(Cs.Literal(true)))),
                    Cs.Return(Cs.Binary(CsOperator.AndAlso, Reversed(End), crossed)))),
                Cs.Return(Cs.Binary(CsOperator.AndAlso, Cs.Unary(CsOperator.Not, Reversed(End)), behind)),
            ])
            .End();
    }

    private static TypeBuilder<FileBuilder> FromEnd(TypeBuilder<FileBuilder> type) => Method(type, "bool", EndsFromEnd)
        .Body(
        [
            .. Ends(),
            Cs.Return(Cs.Binary(CsOperator.OrElse, Reversed(Start), Reversed(End))),
        ])
        .End();

    private static TypeBuilder<FileBuilder> Resolving(TypeBuilder<FileBuilder> type)
    {
        var lower = Cs.Id(Lower);
        var upper = Cs.Id(Upper);
        var count = Cs.Id(Count);
        var none = Cs.Literal(int.MaxValue);
        var held = Plus(Minus(Cs.Id(Last), lower), Cs.Literal(1));
        var fromEnd = Bound("Max", Cs.Literal(0), Minus(count, Value(Start)));
        var within = Bound("Min", count, Value(End));
        return Method(type, "void", Resolve)
            .Parameter(Cs.Type("int"), Length)
            .Parameter(Cs.Type("int"), Lower, "ref")
            .Parameter(Cs.Type("int"), Upper, "ref")
            .Body(
            [
                .. Ends(),
                Cs.Var(Last, Bound("Min", NodeFactory.Unchecked(Minus(Cs.Id(Length), Cs.Literal(1))), upper)),
                Cs.Var(Count, NodeFactory.Conditional(
                    Cs.Binary(CsOperator.LessThanOrEqual, Cs.Id(Length), lower), Cs.Literal(0), held)),
                Cs.Var(First, NodeFactory.Conditional(Reversed(Start), fromEnd, Value(Start))),
                Cs.Var(Past, NodeFactory.Conditional(Reversed(End), Minus(count, Value(End)), within)),
                Cs.If(Cs.Binary(CsOperator.GreaterThanOrEqual, Cs.Id(First), Cs.Id(Past)), Cs.Body(
                    Cs.Statement(Cs.Assign(lower, none)),
                    Cs.Statement(Cs.Assign(upper, none)),
                    Cs.Return())),
                Cs.Statement(Cs.Assign(upper, Minus(Plus(lower, Cs.Id(Past)), Cs.Literal(1)))),
                Cs.Statement(Cs.Assign(lower, Plus(lower, Cs.Id(First)))),
            ])
            .End();
    }

    private static CsStatement[] Ends() =>
        [Cs.Var(Start, Cs.Id(Range).Member("Start")), Cs.Var(End, Cs.Id(Range).Member("End"))];

    private static CsExpression Value(string end) => Cs.Id(end).Member("Value");

    private static CsExpression Reversed(string end) => Cs.Id(end).Member("IsFromEnd");

    private static CsExpression Plus(CsExpression left, CsExpression right) => Cs.Binary(CsOperator.Add, left, right);

    private static CsExpression Minus(CsExpression left, CsExpression right) =>
        Cs.Binary(CsOperator.Subtract, left, right);

    private static CsExpression Bound(string method, CsExpression left, CsExpression right) =>
        NodeFactory.TypeReference(Cs.Type("global::System.Math")).Member(method).Call(left, right);
}
