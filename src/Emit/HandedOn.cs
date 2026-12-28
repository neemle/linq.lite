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

    public static bool Applies(ChainShape shape) => HandedStart.Covers(shape)
        || (Walks(shape) && shape is { LeavesAtTheLink: true, TakesReturned: false });

    public static bool Walks(ChainShape shape) => TerminalForms.OwnFrame(shape.Plan.Terminal.Kind)
        && !TerminalForms.Reduces(shape.Plan.Terminal.Kind);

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
        var element = TypeText.Parse(shape.SignatureText(shape.TerminalIndex));
        var array = TypeSpelling.ArrayOf(element);
        var list = Cs.Generic("global::System.Collections.Generic.List", element);
        return
        [
            .. Rejected(shape),
            Cs.Var(Array, NodeFactory.As(array, Cs.Id(Source))),
            Cs.Var(Listed, NodeFactory.As(list, Cs.Id(Source))),
            Cs.If(
                Cs.Binary(CsOperator.OrElse, IsHeld(Array), Exactly(list)),
                Cs.Body([Held(element), .. Walked(shape, element)])),
            Cs.Return(StandDown.Called(shape, NodeFactory.NullForgiving(Cs.Id(Source)))),
        ];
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

    private static CsStatement[] Walked(ChainShape shape, CsType element)
    {
        var exit = TerminalExit.Of(shape);
        if (shape.Plan.Terminal.Kind == TerminalKind.Aggregate)
        {
            return Folded(shape, element, exit);
        }

        var parts = TerminalForms.Folds(shape.Plan.Terminal.Kind)
            ? FoldTerminal.Parts(shape, exit)
            : PredicateTerminal.Parts(shape, exit);
        return [.. parts.Before, Each(element, Cs.Id(Handed), parts.Element(FusedLoop.Item)), .. parts.After];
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
