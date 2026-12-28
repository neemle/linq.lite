using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Concat of an empty array hands on the other side: an array or an exact list is walked here as System.Linq does.
internal static class HandedOn
{
    private const string Source = "source";

    private const string Array = "array";

    private const string Listed = "listed";

    private const string Handed = "handed";

    private const string Walking = "walking";

    private const int SpannedExtremeMajor = 11;

    public static bool Applies(ChainShape shape) => HandedStart.Covers(shape)
        || (Walks(shape) && shape is { LeavesAtTheLink: true, TakesReturned: false });

    public static bool Walks(ChainShape shape) => TerminalForms.OwnFrame(shape.Plan.Terminal.Kind);

    public static CsStatement[] Before(ChainShape shape, CsExpression source, string link, CsStatement[] carried) =>
    [
        Cs.Local(Cs.Nullable(shape.Carrier), link, NodeFactory.As(shape.Carrier, source)),
        Cs.If(
            Cs.Binary(CsOperator.Equal, Cs.Id(link), Cs.Literal(null)),
            Cs.Body(Statements(shape)),
            Cs.Block(carried)),
    ];

    private static CsStatement[] Statements(ChainShape shape)
    {
        CsStatement[] returned =
            [.. Rejected(shape), Cs.Return(StandDown.Called(shape, NodeFactory.NullForgiving(Cs.Id(Source))))];
        if (OrderedExtreme.CallsNothing(shape))
        {
            return [.. EmptyArray.OverNoOperands(shape), .. returned];
        }

        var element = TypeText.Parse(shape.SignatureText(shape.TerminalIndex));
        var list = Cs.Generic("global::System.Collections.Generic.List", element);
        CsStatement[] walked =
        [
            Cs.Local(
                Cs.Nullable(TypeSpelling.ArrayOf(element)),
                Array,
                NodeFactory.As(TypeSpelling.ArrayOf(element), Cs.Id(Source))),
            Cs.Local(Cs.Nullable(list), Listed, NodeFactory.As(list, Cs.Id(Source))),
            .. Sides(shape, element, list),
            .. OtherSequence(shape, element),
        ];
        return OrderedExtreme.Compares(shape) is { } compares
            ? [.. EmptyArray.OverNoOperands(shape), Cs.If(compares, Cs.Body(walked)), .. returned]
            : [.. returned[..^1], .. walked, returned[^1]];
    }

    private static bool ReadsASpan(ChainShape shape) => !shape.Plan.Terminal.Viewed
        && (!TerminalForms.Reduces(shape.Plan.Terminal.Kind)
            || shape.Plan.Terminal.Kind == TerminalKind.ContainsComparer
            || (shape.Plan.Terminal.LinqMajor >= SpannedExtremeMajor && IsExtreme(shape)));

    private static bool IsExtreme(ChainShape shape) => shape.Plan.Terminal.Kind
        is TerminalKind.MinElement or TerminalKind.MaxElement
        or TerminalKind.MinComparer or TerminalKind.MaxComparer;

    private static CsStatement[] Sides(ChainShape shape, CsType element, CsType list)
    {
        if (ReadsASpan(shape))
        {
            return Spanned(shape, element, list);
        }

        var enumerated = Enumerated(shape, element, list);
        if (shape.Plan.Terminal.Viewed || !IsExtreme(shape))
        {
            return enumerated;
        }

        var older = Cs.Binary(CsOperator.LessThan, ForeignList.RunningMajor, Cs.Literal(SpannedExtremeMajor));
        return [Cs.If(older, Cs.Body(enumerated), Cs.Block([.. Spanned(shape, element, list)]))];
    }

    private static CsStatement[] Spanned(ChainShape shape, CsType element, CsType list) =>
    [
        Cs.If(
            Cs.Binary(CsOperator.OrElse, IsHeld(Array), Exactly(list)),
            Cs.Body([Held(element), .. Walked(shape, element, Handed)])),
    ];

    private static CsStatement[] Enumerated(ChainShape shape, CsType element, CsType list) =>
    [
        Cs.If(IsHeld(Array), Cs.Body(Walked(shape, element, Array))),
        Cs.If(Exactly(list), Cs.Body(Walked(shape, element, Listed))),
    ];

    private static CsStatement[] OtherSequence(ChainShape shape, CsType element) => shape.Plan.Terminal.Kind switch
    {
        var kind when TerminalForms.Reduces(kind) => [],
        TerminalKind.Aggregate => [Cs.If(IsHeld(Source), Cs.Body(Unseeded(shape, element)))],
        _ => [Cs.If(IsHeld(Source), Cs.Body(Walked(shape, element, Source)))],
    };

    private static CsStatement Unseeded(ChainShape shape, CsType element)
    {
        var walking = Cs.Id(Walking);
        var moved = walking.Member("MoveNext").Call();
        var folded = Cs.Id(shape.Accumulator);
        var next = Cs.Id(shape.Plan.Terminal.Arguments[0].Name).Call(folded, walking.Member("Current"));
        var type = Cs.Generic("global::System.Collections.Generic.IEnumerator", element);
        return Cs.Using(
            Cs.Local(type, Walking, Cs.Id(Source).Member("GetEnumerator").Call()),
            Cs.Body(
                Cs.If(Cs.Unary(CsOperator.Not, moved), Cs.Body([.. TerminalExit.Of(shape).Missing])),
                Cs.Local(element, shape.Accumulator, walking.Member("Current")),
                Cs.While(moved, Cs.Body(Cs.Statement(Cs.Assign(folded, next)))),
                Cs.Return(folded)));
    }

    private static IEnumerable<CsStatement> Rejected(ChainShape shape)
    {
        foreach (var argument in shape.CheckedArguments)
        {
            yield return ArgumentChecks.Rejected(argument.Name);
        }
    }

    private static CsExpression IsHeld(string name) =>
        Cs.Binary(CsOperator.NotEqual, Cs.Id(name), Cs.Literal(null));

    private static CsExpression Exactly(CsType list) => Cs.Binary(
        CsOperator.AndAlso,
        IsHeld(Listed),
        Cs.Binary(CsOperator.Equal, Cs.Id(Listed).Member("GetType").Call(), NodeFactory.TypeOf(list)));

    private static CsStatement Held(CsType element)
    {
        var span = Cs.Generic("global::System.ReadOnlySpan", element);
        return Cs.Local(span, Handed, NodeFactory.Conditional(
            IsHeld(Array),
            NodeFactory.New(span, Cs.Id(Array)),
            ToListNames.Marshal("AsSpan").Call(Cs.Id(Listed))));
    }

    private static CsStatement[] Walked(ChainShape shape, CsType element, string side)
    {
        var exit = TerminalExit.Of(shape);
        var kind = shape.Plan.Terminal.Kind;
        if (kind == TerminalKind.Aggregate && side == Handed)
        {
            return Folded(shape, element, exit);
        }

        var parts = TerminalForms.Reduces(kind) ? ReducingTerminal.Parts(shape, exit)
            : TerminalForms.Folds(kind) ? FoldTerminal.Parts(shape, exit)
            : PredicateTerminal.Parts(shape, exit);
        return [.. parts.Before, Each(element, Cs.Id(side), parts.Element(FusedLoop.Item)), .. parts.After];
    }

    private static CsStatement[] Folded(ChainShape shape, CsType element, TerminalExit exit)
    {
        var handed = Cs.Id(Handed);
        var folded = Cs.Id(shape.Accumulator);
        var next = Cs.Id(shape.Plan.Terminal.Arguments[0].Name)
            .Call(folded, NodeFactory.NullForgiving(Cs.Id(FusedLoop.Item)));
        return
        [
            Cs.If(
                Cs.Binary(CsOperator.Equal, handed.Member("Length"), Cs.Literal(0)),
                Cs.Body([.. exit.Missing])),
            Cs.Local(element, shape.Accumulator, NodeFactory.Index(handed, Cs.Literal(0))),
            Each(element, handed.Member("Slice").Call(Cs.Literal(1)), Cs.Statement(Cs.Assign(folded, next))),
            Cs.Return(folded),
        ];
    }

    private static CsStatement Each(CsType element, CsExpression over, params CsStatement[] body) =>
        TypeSpelling.ForEach(element, FusedLoop.Item, over, Cs.Body(body));
}
