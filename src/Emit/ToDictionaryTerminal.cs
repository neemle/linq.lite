using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A Dictionary of the cheap count where there is one, empty and unwalked at zero; then one Add per element.
// Over KeyValuePair elements it is new Dictionary(source, comparer): only a window says a count, zero is walked.
internal static class ToDictionaryTerminal
{
    private const string Capacity = "capacity";

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var map = Cs.Id(shape.Accumulator);
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var comparer = ToHashSetTerminal.Comparers(shape);
        var copied = TerminalForms.TakesKeyValuePairs(shape.Plan.Terminal);
        var counted = copied
            ? shape.State is { Kind: UnitKind.IListSkipTake }
            : shape.State is { CheapCount: true };
        CsExpression[] arguments = counted ? [Cs.Id(Capacity), .. comparer] : comparer;
        if (counted)
        {
            var (counting, whole) = CheapCount.Of(shape);
            var capacity = Cs.Id(Capacity);
            yield return Cs.Var(Capacity, Cs.Literal(0));
            yield return Cs.Block([.. counting, Cs.Statement(Cs.Assign(capacity, whole))]);
            if (!copied)
            {
                var empty = Cs.Binary(CsOperator.Equal, capacity, Cs.Literal(0));
                yield return Cs.If(empty, Cs.Body([.. exit.Answer(NodeFactory.New(type, comparer))]));
            }

        }

        yield return Cs.Local(type, shape.Accumulator, NodeFactory.New(type, arguments));
        var walked = SegmentWalk.Over(shape, shape.Stages, false, current => [Added(shape, map, current)]);
        foreach (var statement in walked.Concat(exit.Answer(map)))
        {
            yield return statement;
        }
    }

    // Behind a Select at a generic site: the carrier hands the elements on, and says the count where it has one.
    public static TerminalParts Parts(ChainShape shape, TerminalExit exit)
    {
        var map = Cs.Id(shape.Accumulator);
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var comparer = ToHashSetTerminal.Comparers(shape);
        CsExpression[] arguments = shape.State is { CheapCount: true }
            ? [Cs.Id(SteppedForm.Stepped).Member(SteppedForm.Sized).Call(), .. comparer]
            : comparer;
        return new TerminalParts(
            [Cs.Local(type, shape.Accumulator, NodeFactory.New(type, arguments))],
            current => [Added(shape, map, current)],
            [.. exit.Answer(map)]);
    }

    // The key selector runs before the element selector, as Add's arguments are read.
    private static CsStatement Added(ChainShape shape, CsExpression map, string current)
    {
        if (TerminalForms.TakesPairs(shape.Plan.Terminal))
        {
            var pairs = TerminalForms.TakesKeyValuePairs(shape.Plan.Terminal);
            return Cs.Statement(map.Member("Add").Call(
                Cs.Id(current).Member(pairs ? "Key" : "Item1"),
                Cs.Id(current).Member(pairs ? "Value" : "Item2")));
        }

        var selectors = TerminalForms.Applied(shape.Plan.Terminal)
            .Select(argument => (CsExpression)Cs.Id(argument.Name).Call(Cs.Id(current)))
            .ToList();
        var value = selectors.Count > 1 ? selectors[1] : Cs.Id(current);
        return Cs.Statement(map.Member("Add").Call(selectors[0], value));
    }
}
