using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Min, Max, MinBy, MaxBy by a comparer, in the reference's order; known element types use the operator.
internal static class OrderedExtreme
{
    private const string Found = "found";

    private const string Extreme = "extreme";

    private const string Chosen = "chosen";

    private const string ChosenKey = "chosenKey";

    private const string CandidateKey = "candidateKey";

    private const string Order = "order";

    private const string Comparer = "global::System.Collections.Generic.Comparer";

    private static readonly HashSet<string> Operated =
    [
        "byte", "sbyte", "short", "ushort", "char", "int", "uint", "long", "ulong", "nint", "nuint",
        "global::System.Int128", "global::System.UInt128",
    ];

    public static TerminalParts OfValue(ChainShape shape, TerminalExit exit) => Value(
        shape, exit, shape.Plan.Terminal.Kind is TerminalKind.MinComparer or TerminalKind.MaxComparer);

    public static TerminalParts ByKey(ChainShape shape, TerminalExit exit) => Key(
        shape, exit, shape.Plan.Terminal.Kind is TerminalKind.MinByComparer or TerminalKind.MaxByComparer);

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

    public static bool CallsNothing(ChainShape shape) =>
        shape.Plan.Terminal.Kind is TerminalKind.MinElement or TerminalKind.MaxElement
        && Operated.Contains(ReducingTerminal.ReadText(shape));

    public static CsExpression? Compares(ChainShape shape)
    {
        var kind = shape.Plan.Terminal.Kind;
        var contains = kind == TerminalKind.ContainsComparer;
        var text = ReducingTerminal.ReadText(shape);
        var orders = kind is (TerminalKind.MinComparer or TerminalKind.MaxComparer) && Operated.Contains(text);
        if (!contains && !orders)
        {
            return null;
        }

        var comparer = Cs.Id(shape.Plan.Terminal.Arguments[contains ? 1 : 0].Name);
        var given = Cs.Binary(CsOperator.NotEqual, comparer, Cs.Literal(null));
        return contains ? given : Cs.Binary(
            CsOperator.AndAlso,
            given,
            Cs.Binary(CsOperator.NotEqual, comparer, Default(TypeText.Parse(text))));
    }

    private static TerminalParts Value(ChainShape shape, TerminalExit exit, bool given)
    {
        var text = ReducingTerminal.ReadText(shape);
        var type = TypeText.Parse(text);
        var extreme = Cs.Id(Extreme);
        var found = Cs.Id(Found);
        var none = Cs.Unary(CsOperator.Not, found);
        CsStatement[] Present(CsExpression value, params CsStatement[] body) => Reductions.NeverNull(text)
            ? body
            : [Cs.If(Cs.Unary(CsOperator.Not, Failures.IsNull(type, value)), Cs.Body(body))];
        CsStatement[] Keep(CsExpression value) =>
            [ReducingTerminal.Set(extreme, value), ReducingTerminal.Set(found, Cs.Literal(true))];
        CsStatement[] Use(CsExpression candidate)
        {
            var value = NodeFactory.NullForgiving(candidate);
            var replaces = Cs.Binary(CsOperator.OrElse, none, Better(shape, text, given, value, extreme));
            return Present(value, Cs.If(replaces, Cs.Body(Keep(value))));
        }

        CsStatement[] First(CsExpression candidate)
        {
            var value = NodeFactory.NullForgiving(candidate);
            return Present(value, [.. Keep(value), Cs.Break()]);
        }

        CsStatement[] Rest(CsExpression candidate)
        {
            var value = NodeFactory.NullForgiving(candidate);
            var beats = Better(shape, text, given, value, extreme);
            return Present(value, Cs.If(beats, Cs.Body(ReducingTerminal.Set(extreme, value))));
        }

        CsStatement[] before =
        [
            .. Held(shape, type, given ? 0 : null),
            Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false)),
            Cs.Local(type, Extreme, ReducingTerminal.Default()),
        ];
        var parts = ReducingTerminal.Over(shape, before, Use, Answered(shape, exit, text, extreme));
        return ReducingTerminal.Opened(shape, parts, First, found, Rest);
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
        Func<string, CsStatement[]> Keyed(Func<CsExpression, CsStatement[]> use) => current =>
        {
            var element = NodeFactory.NullForgiving(Cs.Id(current));
            return [Cs.Block([Cs.Local(type, CandidateKey, selector.Call(element)), .. use(element)])];
        };
        var parts = new TerminalParts(
            before,
            Keyed(element => Compared(shape, keyText, given, element)),
            Answered(shape, exit, text, Cs.Id(Chosen)));
        return parts with { Phases = [.. Phased(shape, keyText, given, Keyed)] };
    }

    private static IEnumerable<ElementPhase> Phased(
        ChainShape shape,
        string keyText,
        bool given,
        Func<Func<CsExpression, CsStatement[]>, Func<string, CsStatement[]>> keyed)
    {
        var type = TypeText.Parse(keyText);
        var found = Cs.Id(Found);
        var held = Cs.Id(ChosenKey);
        var beats = Beats(shape, type, given, Cs.Id(CandidateKey), held);
        CsStatement[] First(CsExpression element) =>
            [.. Kept(element), ReducingTerminal.Set(found, Cs.Literal(true)), Cs.Break()];
        yield return new ElementPhase(null, keyed(First));
        if (Reductions.NeverNull(keyText))
        {
            yield return new ElementPhase(found, keyed(element => [Cs.If(beats, Cs.Body(Kept(element)))]));
            yield break;
        }

        var present = Cs.Unary(CsOperator.Not, Failures.IsNull(type, Cs.Id(CandidateKey)));
        var keyless = Cs.Binary(CsOperator.AndAlso, found, Failures.IsNull(type, held));
        yield return new ElementPhase(
            keyless,
            keyed(element => [Cs.If(present, Cs.Body([.. Kept(element), Cs.Break()]))]));
        var later = Cs.Binary(CsOperator.AndAlso, present, beats);
        yield return new ElementPhase(
            Cs.Unary(CsOperator.Not, Failures.IsNull(type, held)),
            keyed(element => [Cs.If(later, Cs.Body(Kept(element)))]));
    }

    private static CsStatement[] Kept(CsExpression element) =>
    [
        ReducingTerminal.Set(Cs.Id(Chosen), element),
        ReducingTerminal.Set(Cs.Id(ChosenKey), Cs.Id(CandidateKey)),
    ];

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

    private static CsStatement[] Compared(ChainShape shape, string keyText, bool given, CsExpression element)
    {
        var type = TypeText.Parse(keyText);
        var found = Cs.Id(Found);
        var none = Cs.Unary(CsOperator.Not, found);
        var key = Cs.Id(CandidateKey);
        var held = Cs.Id(ChosenKey);
        CsStatement[] take = [.. Kept(element), ReducingTerminal.Set(found, Cs.Literal(true))];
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
            Cs.Local(OrderingType.ComparerOf(type), Order, Cs.Binary(
                CsOperator.Coalesce,
                Cs.Id(shape.Plan.Terminal.Arguments[index].Name),
                Default(type))),
        ]
        : [];

    private static CsExpression Better(
        ChainShape shape,
        string text,
        bool given,
        CsExpression candidate,
        CsExpression held)
    {
        if (given || !Operated.Contains(text))
        {
            return Beats(shape, TypeText.Parse(text), given, candidate, held);
        }

        return Cs.Binary(Least(shape) ? CsOperator.LessThan : CsOperator.GreaterThan, candidate, held);
    }

    private static bool Least(ChainShape shape) =>
        TerminalForms.Method(shape.Plan.Terminal.Kind).StartsWith("Min", StringComparison.Ordinal);

    private static CsExpression Beats(
        ChainShape shape,
        CsType type,
        bool given,
        CsExpression candidate,
        CsExpression held)
    {
        var order = given ? Cs.Id(Order) : Default(type);
        var compared = order.Member("Compare").Call(candidate, held);
        return Cs.Binary(Least(shape) ? CsOperator.LessThan : CsOperator.GreaterThan, compared, Cs.Literal(0));
    }

    private static CsExpression Default(CsType type) => NodeFactory
        .TypeReference(Cs.Generic(Comparer, type)).Member("Default");
}
