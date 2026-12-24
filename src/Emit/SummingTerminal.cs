using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Sum and Average of the reference: the accumulator of each number type, added to in the order of the elements.
internal static class SummingTerminal
{
    private const string Total = "total";

    private const string Tally = "tally";

    private const string Quotient = "quotient";

    public static TerminalParts Sum(ChainShape shape, TerminalExit exit)
    {
        var (core, nullable) = Reductions.Number(ReducingTerminal.ReadText(shape));
        var total = Cs.Id(Total);
        var answer = core == "float" ? NodeFactory.Cast(Cs.Type(core), total) : total;
        CsStatement Add(CsExpression number) => ReducingTerminal.Set(
            total,
            NodeFactory.Checked(Cs.Binary(CsOperator.Add, total, number)));
        return ReducingTerminal.Over(
            shape,
            [Cs.Local(Cs.Type(core == "float" ? "double" : core), Total, Cs.Literal(0))],
            candidate => nullable ? [Present(candidate, Add(Value(candidate)))] : [Add(candidate)],
            [.. exit.Answer(answer)]);
    }

    public static TerminalParts Average(ChainShape shape, TerminalExit exit)
    {
        var (core, nullable) = Reductions.Number(ReducingTerminal.ReadText(shape));
        var whole = core is "int" or "long";
        var wide = whole ? "long" : core == "float" ? "double" : core;
        var total = Cs.Id(Total);
        var tally = Cs.Id(Tally);

        // Negative zero is the one start that adding the first element to leaves as that element, bit for bit.
        var start = wide == "double"
            ? NodeFactory.TypeReference(Cs.Type("double")).Member("NegativeZero")
            : Cs.Literal(0);
        CsStatement[] Add(CsExpression number)
        {
            var added = NodeFactory.Checked(Cs.Binary(CsOperator.Add, total, number));
            var first = Cs.Binary(CsOperator.Equal, tally, Cs.Literal(0));
            return
            [
                ReducingTerminal.Set(total, core == "decimal"
                    ? NodeFactory.Conditional(first, number, added)
                    : added),
                ReducingTerminal.Set(tally, Cs.Binary(CsOperator.Add, tally, Cs.Literal(1))),
            ];
        }

        var none = nullable ? Cs.Return(ReducingTerminal.Default()) : Failures.Missing(shape);
        var empty = Cs.If(Cs.Binary(CsOperator.Equal, tally, Cs.Literal(0)), Cs.Body(none));
        var dividend = whole ? NodeFactory.Cast(Cs.Type("double"), total) : total;
        CsExpression quotient = Cs.Binary(CsOperator.Divide, dividend, tally);
        CsStatement[] answered = core == "float"
            ? [Cs.Var(Quotient, quotient), .. exit.Answer(NodeFactory.Cast(Cs.Type(core), Cs.Id(Quotient)))]
            : [.. exit.Answer(quotient)];
        return ReducingTerminal.Over(
            shape,
            [
                Cs.Local(Cs.Type(wide), Total, start),
                Cs.Local(Cs.Type("long"), Tally, Cs.Literal(0)),
            ],
            candidate => nullable ? [Present(candidate, Add(Value(candidate)))] : Add(candidate),
            [empty, .. answered]);
    }

    private static CsStatement Present(CsExpression candidate, params CsStatement[] body) =>
        Cs.If(candidate.Member("HasValue"), Cs.Body(body));

    private static CsExpression Value(CsExpression candidate) => candidate.Member("GetValueOrDefault").Call();
}
