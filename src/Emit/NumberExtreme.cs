using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Min and Max of a number type, with the NaN rule; an integer seed is reached by every int, so no flag is tested.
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

        return nullable ? OverNullable(shape, exit, core) : OverValue(shape, exit, core);
    }

    private static bool Least(ChainShape shape) =>
        shape.Plan.Terminal.Kind is TerminalKind.MinNumber or TerminalKind.MinSelector;

    private static bool Floating(string core) => core is "float" or "double";

    private static TerminalParts OverIntegers(ChainShape shape, TerminalExit exit, string core)
    {
        var found = Cs.Id(Found);
        var extreme = Cs.Id(Extreme);
        CsStatement[] Use(CsExpression candidate) =>
        [
            Cs.If(
                Cs.Binary(Reaching(shape), candidate, extreme),
                Cs.Body(
                    ReducingTerminal.Set(extreme, candidate),
                    ReducingTerminal.Set(found, Cs.Literal(true)))),
        ];
        var none = Cs.Unary(CsOperator.Not, found);
        CsStatement[] after = [Cs.If(none, Cs.Body(Failures.Missing(shape))), .. exit.Answer(extreme)];
        return ReducingTerminal.Over(
            shape,
            [
                Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false)),
                Cs.Local(Cs.Type(core), Extreme, Farthest(shape, core)),
            ],
            Use,
            after);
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
                Cs.Local(Cs.Nullable(Cs.Type(core)), Extreme, Cs.Literal(null)),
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
        var found = Cs.Id(Found);
        var extreme = Cs.Id(Extreme);
        var none = Cs.Unary(CsOperator.Not, found);
        var least = Least(shape);
        CsStatement[] Keep(CsExpression candidate) =>
        [
            ReducingTerminal.Set(extreme, candidate),
            ReducingTerminal.Set(found, Cs.Literal(true)),
        ];
        CsExpression Beats(CsExpression candidate) =>
            Cs.Binary(least ? CsOperator.LessThan : CsOperator.GreaterThan, candidate, extreme);
        CsStatement[] Use(CsExpression candidate)
        {
            if (!Floating(core))
            {
                return [Cs.If(Cs.Binary(CsOperator.OrElse, none, Beats(candidate)), Cs.Body(Keep(candidate)))];
            }

            if (!least)
            {
                var weak = Cs.Binary(CsOperator.OrElse, none, IsNaN(core, extreme));
                var replaces = Cs.Binary(CsOperator.OrElse, weak, Beats(candidate));
                return [Cs.If(replaces, Cs.Body(Keep(candidate)))];
            }

            var stop = Cs.If(IsNaN(core, candidate), Cs.Body([.. exit.Answer(candidate)]));
            var later = Cs.If(Beats(candidate), Cs.Body(ReducingTerminal.Set(extreme, candidate)), Cs.Block([stop]));
            return [Cs.If(none, Cs.Body([.. Keep(candidate), stop]), Cs.Block([later]))];
        }

        CsStatement[] after = [Cs.If(none, Cs.Body(Failures.Missing(shape))), .. exit.Answer(extreme)];
        return ReducingTerminal.Over(
            shape,
            [
                Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false)),
                Cs.Local(Cs.Type(core), Extreme, Cs.Literal(0)),
            ],
            Use,
            after);
    }

    private static TerminalParts OverNullable(ChainShape shape, TerminalExit exit, string core)
    {
        var extreme = Cs.Id(Extreme);
        var held = extreme.Member("GetValueOrDefault").Call();
        var none = Cs.Unary(CsOperator.Not, extreme.Member("HasValue"));
        var least = Least(shape);
        CsStatement[] Use(CsExpression candidate)
        {
            var value = candidate.Member("GetValueOrDefault").Call();
            var beats = Cs.Binary(least ? CsOperator.LessThan : CsOperator.GreaterThan, value, held);
            var keep = ReducingTerminal.Set(extreme, candidate);
            IEnumerable<CsStatement> body;
            if (!Floating(core))
            {
                body = [Cs.If(Cs.Binary(CsOperator.OrElse, none, beats), Cs.Body(keep))];
            }
            else if (!least)
            {
                var weak = Cs.Binary(CsOperator.OrElse, none, IsNaN(core, held));
                body = [Cs.If(Cs.Binary(CsOperator.OrElse, weak, beats), Cs.Body(keep))];
            }
            else
            {
                var stop = Cs.If(IsNaN(core, value), Cs.Body([.. exit.Answer(candidate)]));
                var later = Cs.If(beats, Cs.Body(keep), Cs.Block([stop]));
                body = [Cs.If(none, Cs.Body(keep, stop), Cs.Block([later]))];
            }

            return [Cs.If(candidate.Member("HasValue"), Cs.Body([.. body]))];
        }

        return ReducingTerminal.Over(
            shape,
            [Cs.Local(Cs.Nullable(Cs.Type(core)), Extreme, Cs.Literal(null))],
            Use,
            [.. exit.Answer(extreme)]);
    }

    private static CsExpression IsNaN(string core, CsExpression value) =>
        NodeFactory.TypeReference(Cs.Type(core)).Member("IsNaN").Call(value);
}
