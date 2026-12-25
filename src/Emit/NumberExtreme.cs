using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Min and Max of a number type: an integer is seeded at the far end; float and double at NaN, one compare each.
internal static class NumberExtreme
{
    private const string Found = "found";

    private const string Extreme = "extreme";

    private const string Bound = "bound";

    public static TerminalParts Parts(ChainShape shape, TerminalExit exit)
    {
        var (core, nullable) = Reductions.Number(ReducingTerminal.ReadText(shape));
        if (core is "int" or "long")
        {
            return nullable ? OverNullableIntegers(shape, exit, core) : OverIntegers(shape, exit, core);
        }

        if (core is "float" or "double")
        {
            return nullable ? OverNullableFloating(shape, exit, core) : OverFloating(shape, exit, core);
        }

        return nullable ? OverNullable(shape, exit, core) : OverValue(shape, exit, core);
    }

    // Named in full: the document for C# 7.3 to 10 drops the ? of a type, which there means an annotation only.
    private static CsType Held(string core) => Cs.Generic("global::System.Nullable", Cs.Type(core));

    private static bool Least(ChainShape shape) =>
        shape.Plan.Terminal.Kind is TerminalKind.MinNumber or TerminalKind.MinSelector;

    private static TerminalParts OverIntegers(ChainShape shape, TerminalExit exit, string core)
    {
        var extreme = Cs.Id(Extreme);
        CsStatement[] Use(CsExpression candidate) =>
            [Cs.If(Cs.Binary(Reaching(shape), candidate, extreme), Cs.Body(Kept(candidate)))];
        return Strictly(shape, Flagged(shape, exit, core, Farthest(shape, core), Use));
    }

    private static TerminalParts OverNullableIntegers(ChainShape shape, TerminalExit exit, string core)
    {
        var extreme = Cs.Id(Extreme);
        var bound = Cs.Id(Bound);
        CsStatement[] Use(CsExpression candidate)
        {
            var value = candidate.Member("GetValueOrDefault").Call();
            var reaches = Cs.Binary(
                CsOperator.AndAlso,
                candidate.Member("HasValue"),
                Cs.Binary(Reaching(shape), value, bound));
            return
            [
                Cs.If(reaches, Cs.Body(
                    ReducingTerminal.Set(bound, value),
                    ReducingTerminal.Set(extreme, candidate))),
            ];
        }

        return ReducingTerminal.Over(
            shape,
            [
                Cs.Local(Held(core), Extreme, Cs.Literal(null)),
                Cs.Local(Cs.Type(core), Bound, Farthest(shape, core)),
            ],
            Use,
            [.. exit.Answer(extreme)]);
    }

    private static CsOperator Reaching(ChainShape shape) =>
        Least(shape) ? CsOperator.LessThanOrEqual : CsOperator.GreaterThanOrEqual;

    private static CsExpression Farthest(ChainShape shape, string core) => NodeFactory
        .TypeReference(Cs.Type(core)).Member(Least(shape) ? "MaxValue" : "MinValue");

    private static TerminalParts OverValue(ChainShape shape, TerminalExit exit, string core)
    {
        var extreme = Cs.Id(Extreme);
        var none = Cs.Unary(CsOperator.Not, Cs.Id(Found));
        CsStatement[] Use(CsExpression candidate)
        {
            var replaces = Cs.Binary(CsOperator.OrElse, none, Beats(shape, candidate, extreme));
            return [Cs.If(replaces, Cs.Body(Kept(candidate)))];
        }

        return Strictly(shape, Flagged(shape, exit, core, Cs.Literal(0), Use));
    }

    private static TerminalParts Strictly(ChainShape shape, TerminalParts parts)
    {
        var extreme = Cs.Id(Extreme);
        return ReducingTerminal.Opened(
            shape,
            parts,
            candidate => [.. Kept(candidate), Cs.Break()],
            Cs.Id(Found),
            candidate =>
                [Cs.If(Beats(shape, candidate, extreme), Cs.Body(ReducingTerminal.Set(extreme, candidate)))]);
    }

    private static TerminalParts OverNullable(ChainShape shape, TerminalExit exit, string core)
    {
        var extreme = Cs.Id(Extreme);
        var held = extreme.Member("GetValueOrDefault").Call();
        var none = Cs.Unary(CsOperator.Not, extreme.Member("HasValue"));
        CsStatement[] Use(CsExpression candidate)
        {
            var value = candidate.Member("GetValueOrDefault").Call();
            var replaces = Cs.Binary(CsOperator.OrElse, none, Beats(shape, value, held));
            var body = Cs.If(replaces, Cs.Body(ReducingTerminal.Set(extreme, candidate)));
            return [Cs.If(candidate.Member("HasValue"), Cs.Body(body))];
        }

        var parts = ReducingTerminal.Over(
            shape,
            [Cs.Local(Held(core), Extreme, Cs.Literal(null))],
            Use,
            [.. exit.Answer(extreme)]);
        return ReducingTerminal.Opened(
            shape,
            parts,
            candidate =>
            [
                Cs.If(candidate.Member("HasValue"), Cs.Body(
                    ReducingTerminal.Set(extreme, candidate),
                    Cs.Break())),
            ],
            extreme.Member("HasValue"),
            candidate =>
            {
                var beats = Beats(shape, candidate.Member("GetValueOrDefault").Call(), held);
                var body = Cs.If(beats, Cs.Body(ReducingTerminal.Set(extreme, candidate)));
                return [Cs.If(candidate.Member("HasValue"), Cs.Body(body))];
            });
    }

    private static TerminalParts OverFloating(ChainShape shape, TerminalExit exit, string core)
    {
        var extreme = Cs.Id(Extreme);
        CsStatement Passed(CsExpression candidate, CsStatement[] keep) => Cs.If(
            Passes(shape, candidate, extreme),
            Cs.Body(Taken(shape, (core, candidate, extreme), exit.Answer(candidate), keep)));
        CsStatement[] Use(CsExpression candidate) => [Passed(candidate, Kept(candidate))];
        return ReducingTerminal.Opened(
            shape,
            Flagged(shape, exit, core, NotANumber(core), Use),
            candidate => [.. Use(candidate), Cs.Break()],
            Cs.Id(Found),
            candidate => [Passed(candidate, [ReducingTerminal.Set(extreme, candidate)])]);
    }

    private static TerminalParts OverNullableFloating(ChainShape shape, TerminalExit exit, string core)
    {
        var extreme = Cs.Id(Extreme);
        var bound = Cs.Id(Bound);
        CsStatement[] Use(CsExpression candidate)
        {
            var value = candidate.Member("GetValueOrDefault").Call();
            CsStatement[] keep =
                [ReducingTerminal.Set(bound, value), ReducingTerminal.Set(extreme, candidate)];
            var body = Cs.If(
                Passes(shape, value, bound),
                Cs.Body(Taken(shape, (core, value, bound), exit.Answer(candidate), keep)));
            return [Cs.If(candidate.Member("HasValue"), Cs.Body(body))];
        }

        return ReducingTerminal.Over(
            shape,
            [
                Cs.Local(Held(core), Extreme, Cs.Literal(null)),
                Cs.Local(Cs.Type(core), Bound, NotANumber(core)),
            ],
            Use,
            [.. exit.Answer(extreme)]);
    }

    private static CsExpression Passes(ChainShape shape, CsExpression value, CsExpression held) => Cs.Unary(
        CsOperator.Not,
        Least(shape)
            ? Cs.Binary(CsOperator.GreaterThanOrEqual, value, held)
            : Cs.Binary(CsOperator.GreaterThanOrEqual, held, value));

    private static CsStatement[] Taken(
        ChainShape shape,
        (string Core, CsExpression Value, CsExpression Held) read,
        IEnumerable<CsStatement> answered,
        CsStatement[] keep)
    {
        if (Least(shape))
        {
            return [Cs.If(IsNaN(read.Core, read.Value), Cs.Body([.. answered])), .. keep];
        }

        var number = Cs.Unary(CsOperator.Not, IsNaN(read.Core, read.Value));
        return [Cs.If(Cs.Binary(CsOperator.OrElse, number, IsNaN(read.Core, read.Held)), Cs.Body(keep))];
    }

    private static CsExpression Beats(ChainShape shape, CsExpression candidate, CsExpression held) =>
        Cs.Binary(Least(shape) ? CsOperator.LessThan : CsOperator.GreaterThan, candidate, held);

    private static CsStatement[] Kept(CsExpression candidate) =>
    [
        ReducingTerminal.Set(Cs.Id(Extreme), candidate),
        ReducingTerminal.Set(Cs.Id(Found), Cs.Literal(true)),
    ];

    private static TerminalParts Flagged(
        ChainShape shape,
        TerminalExit exit,
        string core,
        CsExpression seed,
        Func<CsExpression, CsStatement[]> use)
    {
        var none = Cs.Unary(CsOperator.Not, Cs.Id(Found));
        CsStatement[] after =
            [Cs.If(none, Cs.Body(Failures.Missing(shape))), .. exit.Answer(Cs.Id(Extreme))];
        return ReducingTerminal.Over(
            shape,
            [Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false)), Cs.Local(Cs.Type(core), Extreme, seed)],
            use,
            after);
    }

    private static CsExpression NotANumber(string core) =>
        NodeFactory.TypeReference(Cs.Type(core)).Member("NaN");

    private static CsExpression IsNaN(string core, CsExpression value) =>
        NodeFactory.TypeReference(Cs.Type(core)).Member("IsNaN").Call(value);
}
