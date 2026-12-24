using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Min, Max, MinBy and MaxBy by a comparer: what the reference compares, in its order, and where null is stepped over.
internal static class OrderedExtreme
{
    private const string Found = "found";

    private const string Extreme = "extreme";

    private const string Chosen = "chosen";

    private const string ChosenKey = "chosenKey";

    private const string CandidateKey = "candidateKey";

    private const string Order = "order";

    private const string Comparer = "global::System.Collections.Generic.Comparer";

    public static TerminalParts OfValue(ChainShape shape, TerminalExit exit) => Value(
        shape, exit, shape.Plan.Terminal.Kind is TerminalKind.MinComparer or TerminalKind.MaxComparer);

    public static TerminalParts ByKey(ChainShape shape, TerminalExit exit) => Key(
        shape, exit, shape.Plan.Terminal.Kind is TerminalKind.MinByComparer or TerminalKind.MaxByComparer);

    // The walk that compares through Comparer<T>.Default itself, and the test that chooses it.
    public static (CsExpression Test, TerminalParts Parts)? Defaulted(ChainShape shape, TerminalExit exit)
    {
        var (walk, compared) = shape.Plan.Terminal.Kind switch
        {
            TerminalKind.MinComparer or TerminalKind.MaxComparer =>
                (Value(shape, exit, false), ReducingTerminal.ReadText(shape)),
            TerminalKind.MinByComparer or TerminalKind.MaxByComparer =>
                (Key(shape, exit, false), Reductions.Accumulated(shape.Plan.Terminal)),
            _ => (null, string.Empty),
        };
        return walk is null
            ? null
            : (Cs.Binary(CsOperator.Equal, Cs.Id(Order), Default(TypeText.Parse(compared))), walk);
    }

    private static TerminalParts Value(ChainShape shape, TerminalExit exit, bool given)
    {
        var text = ReducingTerminal.ReadText(shape);
        var type = TypeText.Parse(text);
        var extreme = Cs.Id(Extreme);
        var found = Cs.Id(Found);
        var none = Cs.Unary(CsOperator.Not, found);
        CsStatement[] Use(CsExpression candidate)
        {
            var value = NodeFactory.NullForgiving(candidate);
            var replaces = Cs.Binary(CsOperator.OrElse, none, Beats(shape, type, given, value, extreme));
            var keep = Cs.If(replaces, Cs.Body(
                ReducingTerminal.Set(extreme, value),
                ReducingTerminal.Set(found, Cs.Literal(true))));
            return Reductions.NeverNull(text)
                ? [keep]
                : [Cs.If(Cs.Unary(CsOperator.Not, Failures.IsNull(type, value)), Cs.Body(keep))];
        }

        CsStatement[] before =
        [
            .. Held(shape, type, given ? 0 : null),
            Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false)),
            Cs.Local(type, Extreme, ReducingTerminal.Default()),
        ];
        return ReducingTerminal.Over(shape, before, Use, Answered(shape, exit, text, extreme));
    }

    private static TerminalParts Key(ChainShape shape, TerminalExit exit, bool given)
    {
        var text = shape.ElementText(shape.TerminalIndex);
        var keyText = Reductions.Accumulated(shape.Plan.Terminal);
        var type = TypeText.Parse(keyText);
        CsStatement[] before =
        [
            .. Held(shape, type, given ? 1 : null),
            Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false)),
            Cs.Local(TypeText.Parse(text), Chosen, ReducingTerminal.Default()),
            Cs.Local(type, ChosenKey, ReducingTerminal.Default()),
        ];
        var selector = Cs.Id(shape.Plan.Terminal.Arguments[0].Name);
        return new TerminalParts(
            before,
            current =>
            [
                Cs.Block(
                [
                    Cs.Var(CandidateKey, selector.Call(NodeFactory.NullForgiving(Cs.Id(current)))),
                    .. Keyed(shape, keyText, given, NodeFactory.NullForgiving(Cs.Id(current))),
                ]),
            ],
            Answered(shape, exit, text, Cs.Id(Chosen)));
    }

    public static IEnumerable<CsStatement> OverNothing(ChainShape shape, string text)
    {
        if (Reductions.NeverNull(text))
        {
            return [Failures.Missing(shape)];
        }

        var absent = Failures.IsNull(TypeText.Parse(text), ReducingTerminal.Default());
        return
        [
            Cs.If(Cs.Unary(CsOperator.Not, absent), Cs.Body(Failures.Missing(shape))),
            Cs.Return(ReducingTerminal.Default()),
        ];
    }

    private static IEnumerable<CsStatement> Keyed(ChainShape shape, string keyText, bool given, CsExpression current)
    {
        var type = TypeText.Parse(keyText);
        var found = Cs.Id(Found);
        var none = Cs.Unary(CsOperator.Not, found);
        var key = Cs.Id(CandidateKey);
        var held = Cs.Id(ChosenKey);
        CsStatement[] take =
        [
            ReducingTerminal.Set(Cs.Id(Chosen), current),
            ReducingTerminal.Set(held, key),
            ReducingTerminal.Set(found, Cs.Literal(true)),
        ];
        var beats = Beats(shape, type, given, key, held);
        if (Reductions.NeverNull(keyText))
        {
            return [Cs.If(Cs.Binary(CsOperator.OrElse, none, beats), Cs.Body(take))];
        }

        var present = Cs.Unary(CsOperator.Not, Failures.IsNull(type, key));
        var later = Cs.If(Cs.Binary(CsOperator.AndAlso, present, beats), Cs.Body(take));
        var over = Cs.If(Failures.IsNull(type, held), Cs.Body(Cs.If(present, Cs.Body(take))), Cs.Block([later]));
        return [Cs.If(none, Cs.Body(take), Cs.Block([over]))];
    }

    private static CsStatement[] Answered(ChainShape shape, TerminalExit exit, string text, CsExpression held)
    {
        var none = Cs.Unary(CsOperator.Not, Cs.Id(Found));
        CsExpression raises = Reductions.NeverNull(text)
            ? none
            : Cs.Binary(
                CsOperator.AndAlso,
                none,
                Cs.Unary(CsOperator.Not, Failures.IsNull(TypeText.Parse(text), held)));
        return [Cs.If(raises, Cs.Body(Failures.Missing(shape))), .. exit.Answer(held)];
    }

    private static CsStatement[] Held(ChainShape shape, CsType type, int? argument) => argument is { } index
        ?
        [
            Cs.Var(Order, Cs.Binary(
                CsOperator.Coalesce,
                Cs.Id(shape.Plan.Terminal.Arguments[index].Name),
                Default(type))),
        ]
        : [];

    private static CsExpression Beats(
        ChainShape shape,
        CsType type,
        bool given,
        CsExpression candidate,
        CsExpression held)
    {
        var order = given ? Cs.Id(Order) : Default(type);
        var compared = order.Member("Compare").Call(candidate, held);
        var least = TerminalForms.Method(shape.Plan.Terminal.Kind).StartsWith("Min", StringComparison.Ordinal);
        return Cs.Binary(least ? CsOperator.LessThan : CsOperator.GreaterThan, compared, Cs.Literal(0));
    }

    private static CsExpression Default(CsType type) => NodeFactory
        .TypeReference(Cs.Generic(Comparer, type)).Member("Default");
}
