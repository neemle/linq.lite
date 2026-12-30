using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A Concat of an empty array hands on an array or exact list: a terminal that raises over it is answered here.
internal static class HandedTerminal
{
    private const string Array = "array";

    private const string Listed = "listed";

    private const string Handed = "handed";

    private const string Walk = "Walk";

    private const string Item = "item";

    private const string Position = "position";

    private const string Found = "found";

    private const string Kept = "kept";

    public static IEnumerable<CsStatement> Answered(ChainShape shape, CsExpression source)
    {
        var body = Applies(shape) ? Body(shape) : [];
        if (body.Length == 0)
        {
            return [];
        }

        var element = TypeText.Parse(shape.SignatureText(shape.TerminalIndex));
        var list = Cs.Generic("global::System.Collections.Generic.List", element);
        var type = Cs.Nullable(TypeSpelling.ArrayOf(element));
        var exact = Cs.Binary(
            CsOperator.AndAlso,
            IsHeld(Listed),
            Cs.Binary(CsOperator.Equal, Cs.Id(Listed).Member("GetType").Call(), NodeFactory.TypeOf(list)));
        return
        [
            Cs.Local(type, Array, NodeFactory.As(TypeSpelling.ArrayOf(element), source)),
            Cs.Local(Cs.Nullable(list), Listed, NodeFactory.As(list, source)),
            Cs.If(Cs.Binary(CsOperator.OrElse, IsHeld(Array), exact), Cs.Body(body)),
        ];
    }

    private static bool Applies(ChainShape shape) => !shape.Plan.Terminal.Viewed
        && shape.Plan.Stages is { Length: > 0 } stages
        && stages[stages.Length - 1].Operator == OperatorKind.Concat
        && (shape.Plan.Root == RootKind.Array || stages.Any(stage => stage.OperandRoot == RootKind.Array));

    private static CsStatement[] Body(ChainShape shape) =>
        TerminalForms.TakesPredicate(shape.Plan.Terminal.Kind) ? Walked(shape) : Read(shape);

    private static CsStatement[] Read(ChainShape shape) => shape.Plan.Terminal.Kind switch
    {
        TerminalKind.ElementAt => [Indexed(shape), .. At(shape)],
        TerminalKind.Single or TerminalKind.SingleOrDefault => [Indexed(shape), .. Lone(shape)],
        TerminalKind.ToHashSet => [Indexed(shape), Cs.Return(Built(shape, Cs.Id(Handed)))],
        TerminalKind.ToDictionary or TerminalKind.ToDictionaryElements
            when !TerminalForms.TakesPairs(shape.Plan.Terminal) =>
            [Cs.Local(Span(shape), Handed, Spanned(shape)), .. Mapped(shape)],
        _ => [],
    };

    private static CsStatement[] Walked(ChainShape shape) => shape.Plan.Terminal.Kind switch
    {
        TerminalKind.FirstPredicate or TerminalKind.FirstOrDefaultPredicate =>
            Called(shape, Spanned(shape), Span(shape), Forward(shape)),
        TerminalKind.LastPredicate or TerminalKind.LastOrDefaultPredicate =>
            Called(shape, Listing(shape), List(shape), Backward(shape)),
        TerminalKind.SinglePredicate or TerminalKind.SingleOrDefaultPredicate =>
            Called(shape, Spanned(shape), Span(shape), Alone(shape)),
        _ => [],
    };

    private static CsExpression Built(ChainShape shape, params CsExpression[] first) => NodeFactory.New(
        TypeText.Parse(shape.Signature.ResultType), [.. first, .. ToHashSetTerminal.Comparers(shape)]);

    private static CsStatement[] Mapped(ChainShape shape)
    {
        var arguments = shape.Signature.Arguments;
        var item = Cs.Id(Item);
        var key = Cs.Id(arguments[0].Name).Call(item);
        var value = shape.Plan.Terminal.Kind == TerminalKind.ToDictionaryElements
            ? Cs.Id(arguments[1].Name).Call(item)
            : item;
        var map = Cs.Id(Kept);
        return
        [
            Cs.Local(
                TypeText.Parse(shape.Signature.ResultType), Kept, Built(shape, Cs.Id(Handed).Member("Length"))),
            Each(shape, Cs.Statement(map.Member("Add").Call(key, value))),
            Cs.Return(map),
        ];
    }

    private static CsType Span(ChainShape shape) =>
        Cs.Generic("global::System.ReadOnlySpan", TypeText.Parse(shape.SignatureText(shape.TerminalIndex)));

    private static CsType List(ChainShape shape) => Cs.Generic(
        "global::System.Collections.Generic.IList", TypeText.Parse(shape.SignatureText(shape.TerminalIndex)));

    private static CsExpression Spanned(ChainShape shape) => NodeFactory.Conditional(
        IsHeld(Array),
        NodeFactory.New(Span(shape), Cs.Id(Array)),
        ToListNames.Marshal("AsSpan").Call(Cs.Id(Listed)));

    private static CsExpression Listing(ChainShape shape) => NodeFactory.Conditional(
        IsHeld(Array), NodeFactory.Cast(List(shape), Cs.Id(Array)), NodeFactory.NullForgiving(Cs.Id(Listed)));

    private static CsStatement Indexed(ChainShape shape) => Cs.Local(List(shape), Handed, Listing(shape));

    private static CsStatement[] At(ChainShape shape)
    {
        var argument = shape.Signature.Arguments[0];
        CsExpression index = Cs.Id(argument.Name);
        var position = Cs.Id(Position);
        var count = Cs.Id(Handed).Member("Count");
        var outside = Cs.Binary(
            CsOperator.GreaterThanOrEqual, NodeFactory.Unsigned(position), NodeFactory.Unsigned(count));
        return
        [
            NodeFactory.Int(
                Position,
                TerminalForms.IsIndexValue(argument.TypeText) ? index.Member("GetOffset").Call(count) : index),
            Cs.If(outside, Cs.Body(Failures.OverAnEmptyArray(shape))),
            Cs.Return(NodeFactory.Index(Cs.Id(Handed), position)),
        ];
    }

    private static CsStatement[] Lone(ChainShape shape)
    {
        var count = Cs.Id(Handed).Member("Count");
        var exit = TerminalExit.Of(shape);
        return
        [
            Cs.If(Cs.Binary(CsOperator.GreaterThan, count, Cs.Literal(1)), Cs.Body([.. exit.Second])),
            Cs.If(Cs.Binary(CsOperator.Equal, count, Cs.Literal(0)), Cs.Body(Missing(shape))),
            Cs.Return(NodeFactory.Index(Cs.Id(Handed), Cs.Literal(0))),
        ];
    }

    private static CsStatement[] Called(ChainShape shape, CsExpression given, CsType type, CsStatement[] walk)
    {
        var arguments = shape.Signature.Arguments;
        var function = new CsStatement(StatementKind.LocalFunction, null!, string.Empty)
        {
            Function = new CsMethod(TypeText.Parse(shape.Signature.ResultType), Walk)
            {
                Modifiers = new Values<string>(["static"]),
                Attributes = new Values<CsAttribute>([SiteBuilder.Impl("NoInlining")]),
                Parameters = new Values<CsParameter>(
                [
                    new CsParameter(type, Handed),
                    .. arguments.Select(one => new CsParameter(TypeText.Parse(one.TypeText), one.Name)),
                ]),
                Body = Cs.Body(walk),
            },
        };
        CsExpression[] passed = [given, .. arguments.Select(one => Cs.Id(one.Name))];
        return [Cs.Return(Cs.Id(Walk).Call(passed)), function];
    }

    private static CsStatement[] Forward(ChainShape shape) =>
        [Each(shape, Matched(shape, Cs.Return(Cs.Id(Item)))), .. Missing(shape)];

    private static CsStatement[] Backward(ChainShape shape)
    {
        var element = TypeText.Parse(shape.SignatureText(shape.TerminalIndex));
        var position = Cs.Id(Position);
        var last = Arithmetic.Difference(Cs.Id(Handed).Member("Count"), Cs.Literal(1));
        var walk = Cs.For(
            NodeFactory.Counter(Position, last),
            Cs.Binary(CsOperator.GreaterThanOrEqual, position, Cs.Literal(0)),
            new Values<CsExpression>([Arithmetic.Previous(position)]),
            Cs.Body(
                Cs.Local(element, Item, NodeFactory.Index(Cs.Id(Handed), position)),
                Matched(shape, Cs.Return(Cs.Id(Item)))));
        return [walk, .. Missing(shape)];
    }

    private static CsStatement[] Alone(ChainShape shape)
    {
        var element = TypeText.Parse(shape.SignatureText(shape.TerminalIndex));
        var exit = TerminalExit.Of(shape);
        var found = Cs.Id(Found);
        CsStatement[] kept =
        [
            Cs.If(found, Cs.Body([.. exit.Second])),
            Cs.Statement(Cs.Assign(found, Cs.Literal(true))),
            Cs.Statement(Cs.Assign(Cs.Id(Kept), Cs.Id(Item))),
        ];
        return
        [
            Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false)),
            Cs.Local(element, Kept, NodeFactory.NullForgiving(NodeFactory.Default())),
            Each(shape, Matched(shape, kept)),
            Cs.If(found, Cs.Body(Cs.Return(Cs.Id(Kept)))),
            .. Missing(shape),
        ];
    }

    private static CsStatement Each(ChainShape shape, CsStatement body) => TypeSpelling.ForEach(
        TypeText.Parse(shape.SignatureText(shape.TerminalIndex)), Item, Cs.Id(Handed), Cs.Body(body));

    private static CsStatement Matched(ChainShape shape, params CsStatement[] matched) => Cs.If(
        Cs.Id(shape.Signature.Arguments[0].Name).Call(Cs.Id(Item)), Cs.Body(matched));

    private static CsStatement[] Missing(ChainShape shape) =>
        TerminalForms.Result(shape.Plan.Terminal.Kind) == ResultForm.ElementOrDefault
            ? [EmptyArray.Answer(shape)]
            : [Failures.Missing(shape)];

    private static CsExpression IsHeld(string name) =>
        Cs.Binary(CsOperator.NotEqual, Cs.Id(name), Cs.Literal(null));
}
