using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// SelectMany as the last link: Count, Contains, ToArray and ToList ask each inner sequence, as its iterator does.
internal static class SelectManyTerminal
{
    public const string AddRange = "AddRange";

    private static readonly HashSet<TerminalKind> Asking =
        [TerminalKind.Count, TerminalKind.Contains, TerminalKind.ToArray, TerminalKind.ToList];

    public static bool Applies(ChainShape shape) =>
        shape is { Compact: false, Stages: > 0, State.Kind: UnitKind.SelectManySequence }
        && Asking.Contains(shape.Plan.Terminal.Kind);

    public static bool Gathers(ChainShape shape) =>
        Applies(shape) && shape.Plan.Terminal.Kind is TerminalKind.ToArray or TerminalKind.ToList;

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit) =>
        shape.Plan.Terminal.Kind switch
        {
            TerminalKind.Count => Counted(shape, exit),
            TerminalKind.Contains => Searched(shape, exit),
            _ => BufferedCollection.Over(
                shape,
                builder => Walked(shape, inner => Cs.Statement(builder.Member(AddRange).Call(inner))),
                builder => exit.Answer(builder.Member(TerminalForms.Method(shape.Plan.Terminal.Kind)).Call())),
        };

    // The links before this one as the fused loop walks them, then what is done with the inner sequence.
    private static IEnumerable<CsStatement> Walked(ChainShape shape, Func<CsExpression, CsStatement> use)
    {
        var last = shape.Stages - 1;
        var body = new List<CsStatement>();
        var current = FusedLoop.Between(shape, 0..last, FusedLoop.Item, false, body);
        body.Add(use(Cs.Id(shape.Local(last)).Call(Cs.Id(current))));
        return FusedLoop.Over(shape, body);
    }

    private static IEnumerable<CsStatement> Counted(ChainShape shape, TerminalExit exit)
    {
        var total = Cs.Id(shape.Accumulator);
        CsStatement Added(CsExpression inner)
        {
            var counted = ForeignList.Linq("Count").Call(inner);
            return Cs.Statement(Cs.Assign(total, NodeFactory.Checked(Cs.Binary(CsOperator.Add, total, counted))));
        }

        return [NodeFactory.Int(shape.Accumulator, Cs.Literal(0)), .. Walked(shape, Added), .. exit.Answer(total)];
    }

    private static IEnumerable<CsStatement> Searched(ChainShape shape, TerminalExit exit)
    {
        var value = Cs.Id(shape.Plan.Terminal.Arguments[0].Name);
        CsStatement Asked(CsExpression inner) => Cs.If(
            ForeignList.Linq("Contains").Call(inner, value),
            Cs.Body([.. exit.Answer(Cs.Literal(true))]));

        return Walked(shape, Asked).Concat(exit.Missing);
    }
}
