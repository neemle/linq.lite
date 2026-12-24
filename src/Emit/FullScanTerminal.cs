using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class FullScanTerminal
{
    private const string Found = "found";
    private const string Kept = "kept";

    public static IEnumerable<CsStatement> Closed(ChainShape shape, TerminalExit exit) =>
        Statements(shape, shape.Cut, exit);

    public static IEnumerable<CsStatement> Matching(ChainShape shape, TerminalExit exit) =>
        Statements(shape, shape.Stages, exit);

    public static IEnumerable<CsStatement> Trailing(ChainShape shape, TerminalExit exit) =>
        Statements(shape, shape.TrailingCut, exit);

    private static IEnumerable<CsStatement> Statements(ChainShape shape, int cut, TerminalExit exit)
    {
        yield return Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false));
        yield return Cs.Local(shape.Element(cut), Kept, NodeFactory.NullForgiving(NodeFactory.Default()));
        foreach (var statement in SegmentWalk.Over(
            shape,
            cut,
            false,
            current => [.. TerminalTest.Refused(shape, current), .. Keeping(current, exit)],
            current => TerminalTest.Guarded(shape, current, Keeping(current, exit))))
        {
            yield return statement;
        }

        var after = new List<CsStatement>();
        var last = FusedLoop.Between(shape, cut..shape.Stages, Kept, false, after);
        after.AddRange(exit.Answer(Cs.Id(last)));
        yield return Cs.If(Cs.Id(Found), Cs.Body([.. after]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    private static CsStatement[] Keeping(string current, TerminalExit exit) =>
    [
        .. exit.Second.Count > 0 ? new[] { Cs.If(Cs.Id(Found), Cs.Body([.. exit.Second])) } : [],
        Cs.Statement(Cs.Assign(Cs.Id(Kept), Cs.Id(current))),
        Cs.Statement(Cs.Assign(Cs.Id(Found), Cs.Literal(true))),
    ];
}
