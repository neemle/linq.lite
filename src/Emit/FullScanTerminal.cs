using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class FullScanTerminal
{
    private const string Found = "found";
    private const string Kept = "kept";

    public static IEnumerable<CsStatement> Closed(ChainShape shape, TerminalExit exit) =>
        Statements(shape, shape.Cut, exit, shape.Cut < shape.Stages);

    public static IEnumerable<CsStatement> Matching(ChainShape shape, TerminalExit exit) =>
        Statements(shape, shape.Stages, exit, false);

    public static IEnumerable<CsStatement> Trailing(ChainShape shape, TerminalExit exit) =>
        Statements(shape, shape.TrailingCut, exit, false);

    private static IEnumerable<CsStatement> Statements(
        ChainShape shape,
        int cut,
        TerminalExit exit,
        bool mapsBeforeTheDispose)
    {
        yield return Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false));
        yield return Cs.Local(shape.Element(cut), Kept, NodeFactory.NullForgiving(NodeFactory.Default()));
        var body = new List<CsStatement>();
        var current = FusedLoop.Between(shape, 0..cut, FusedLoop.Item, false, body);
        TerminalTest.Refuse(shape, current, body);
        if (exit.Second.Count > 0)
        {
            body.Add(Cs.If(Cs.Id(Found), Cs.Body([.. exit.Second])));
        }

        body.Add(Cs.Statement(Cs.Assign(Cs.Id(Kept), Cs.Id(current))));
        body.Add(Cs.Statement(Cs.Assign(Cs.Id(Found), Cs.Literal(true))));
        var after = new List<CsStatement>();
        var last = FusedLoop.Between(shape, cut..shape.Stages, Kept, false, after);
        after.AddRange(exit.Answer(Cs.Id(last)));
        var answer = Cs.If(Cs.Id(Found), Cs.Body([.. after]));
        foreach (var statement in FusedLoop.Over(shape, body, mapsBeforeTheDispose ? answer : null))
        {
            yield return statement;
        }

        yield return answer;
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }
}
