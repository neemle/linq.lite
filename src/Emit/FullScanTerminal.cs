using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class FullScanTerminal
{
    private const string Found = "found";
    private const string Kept = "kept";

    public static IEnumerable<CsStatement> Closed(ChainShape shape, TerminalExit exit) => OpenCut.Applies(shape)
        ? OpenCut.Tests(shape).Concat(OpenCut.Declared(shape)).Concat(Statements(shape, shape.Cut, exit))
        : Statements(shape, shape.Cut, exit);

    public static IEnumerable<CsStatement> Matching(ChainShape shape, TerminalExit exit) =>
        Statements(shape, shape.Stages, exit);

    public static IEnumerable<CsStatement> Trailing(ChainShape shape, TerminalExit exit) =>
        Statements(shape, shape.TrailingCut, exit);

    private static IEnumerable<CsStatement> Statements(ChainShape shape, int cut, TerminalExit exit)
    {
        yield return Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false));
        yield return Cs.Local(shape.Element(cut), Kept, NodeFactory.NullForgiving(NodeFactory.Default()));
        var open = OpenCut.Applies(shape) && cut == shape.Cut;
        foreach (var statement in SegmentWalk.Over(
            shape,
            cut,
            false,
            current => [.. TerminalTest.Refused(shape, current), .. Keeping(shape, current, open, exit)],
            current => TerminalTest.Guarded(shape, current, Keeping(shape, current, open, exit))))
        {
            yield return statement;
        }

        var after = new List<CsStatement>();
        var last = open
            ? OpenCut.OnTheAnswer(shape, Kept, after)
            : FusedLoop.Between(shape, cut..shape.Stages, Kept, false, after);
        after.AddRange(exit.Answer(Cs.Id(last)));
        yield return Cs.If(Cs.Id(Found), Cs.Body([.. after]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    private static CsStatement[] Keeping(ChainShape shape, string current, bool open, TerminalExit exit) =>
    [
        .. exit.Second.Count > 0 ? new[] { Cs.If(Cs.Id(Found), Cs.Body([.. exit.Second])) } : [],
        Cs.Statement(Cs.Assign(Cs.Id(Kept), Cs.Id(current))),
        .. open ? OpenCut.InTheScan(shape, Kept) : [],
        Cs.Statement(Cs.Assign(Cs.Id(Found), Cs.Literal(true))),
    ];
}
