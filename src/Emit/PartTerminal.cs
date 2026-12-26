using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A terminal over a wrapper: the outermost object of the reference tries to answer, then nothing was found.
internal static class PartTerminal
{
    public static IEnumerable<CsStatement> AnyCounted(ChainShape shape, TerminalExit exit)
    {
        var stages = Enumerable.Range(0, shape.TerminalIndex).ToList();
        if (stages.FindLastIndex(shape.IsItem) > stages.FindIndex(shape.IsSequence))
        {
            return exit.Answer(Cs.Literal(true));
        }

        var (counting, whole) = WrappedTerminal.Cheap(shape);
        return counting.Concat(exit.Answer(Cs.Binary(CsOperator.NotEqual, whole, Cs.Literal(0))));
    }

    public static IEnumerable<CsStatement> Any(ChainShape shape, TerminalExit exit) =>
        Finished(PartEnds.First(shape, shape.TerminalIndex, _ => exit.Answer(Cs.Literal(true))), exit);

    public static IEnumerable<CsStatement> First(ChainShape shape, TerminalExit exit) =>
        Finished(PartEnds.First(shape, shape.TerminalIndex, exit.Answer), exit);

    public static IEnumerable<CsStatement> Last(ChainShape shape, TerminalExit exit) =>
        Finished(PartEnds.Last(shape, shape.TerminalIndex, exit.Answer), exit);

    public static IEnumerable<CsStatement> At(ChainShape shape, TerminalExit exit) => Finished(
        PartPlaces.At(shape, shape.TerminalIndex, Cs.Id(ElementAtTerminal.IndexName(shape)), exit.Answer),
        exit);

    public static IEnumerable<CsStatement> Contains(ChainShape shape, TerminalExit exit) =>
        Finished(PartSearch.Has(shape, shape.TerminalIndex, exit), exit);

    private static IEnumerable<CsStatement> Finished(PartTry tried, TerminalExit exit) =>
        tried.Always ? tried.Statements : tried.Statements.Concat(exit.Missing);
}
