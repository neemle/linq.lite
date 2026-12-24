using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Selectors that run in the scan where a later result is a value type and on the answer alone where none is.
internal static class OpenCut
{
    private const string Early = "early";
    private const string Kept = "kept";

    public static bool Applies(ChainShape shape) => shape.Undecided.Count > 0;

    // One constant per instantiation for each place the deferred selectors can start at, the last one first.
    public static IEnumerable<CsStatement> Tests(ChainShape shape)
    {
        CsExpression? later = null;
        foreach (var stage in shape.Undecided.Reverse())
        {
            var value = StandDown.IsValue(shape.Element(stage + 1));
            var test = later is null ? value : Cs.Binary(CsOperator.OrElse, value, later);
            yield return Cs.Local(Cs.Type("bool"), Early + stage, test);
            later = Cs.Id(Early + stage);
        }
    }

    public static IEnumerable<CsStatement> Declared(ChainShape shape) => Movable(shape).Select(stage =>
        Cs.Local(shape.Element(stage + 1), Kept + stage, NodeFactory.NullForgiving(NodeFactory.Default())));

    public static IEnumerable<CsStatement> InTheScan(ChainShape shape, string input) => Moved(shape, input, true);

    // The selectors the scan left, down to the value a terminal answers.
    public static string OnTheAnswer(ChainShape shape, string input, List<CsStatement> body)
    {
        body.AddRange(Moved(shape, input, false));
        return FusedLoop.Between(shape, shape.Undecided[^1]..shape.Stages, Kept + Movable(shape).Last(), false, body);
    }

    private static IEnumerable<int> Movable(ChainShape shape) =>
        Enumerable.Range(shape.Cut, shape.Undecided[^1] - shape.Cut).Where(shape.IsDelegate);

    private static IEnumerable<CsStatement> Moved(ChainShape shape, string input, bool early)
    {
        foreach (var stage in Movable(shape))
        {
            var test = Cs.Id(Early + shape.Undecided.First(later => later > stage));
            var value = Cs.Id(shape.Local(stage)).Call(Cs.Id(input));
            yield return Cs.If(
                early ? test : Cs.Unary(CsOperator.Not, test),
                Cs.Body(Cs.Statement(Cs.Assign(Cs.Id(Kept + stage), value))));
            input = Kept + stage;
        }
    }
}
