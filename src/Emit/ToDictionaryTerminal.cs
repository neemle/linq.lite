using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A Dictionary of the cheap count where there is one, empty and unwalked at zero; then one Add per element.
// Over KeyValuePair elements it is new Dictionary(source, comparer): only an ICollection<T> (a window, a bare Repeat)
// says a count, and zero is walked.
internal static class ToDictionaryTerminal
{
    private const string Capacity = "capacity";

    private const string Listed = "probed";

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var map = Cs.Id(shape.Accumulator);
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var comparer = ToHashSetTerminal.Comparers(shape);
        var copied = TerminalForms.TakesKeyValuePairs(shape.Plan.Terminal);
        var probed = !copied && MayBeListed(shape);
        var counted = probed || (copied ? shape.State is { IsCollection: true } : CheapCount.Known(shape));
        CsExpression[] arguments = counted ? [Cs.Id(Capacity), .. comparer] : comparer;
        if (probed)
        {
            foreach (var statement in Probed(shape, exit, NodeFactory.New(type, comparer)))
            {
                yield return statement;
            }
        }
        else if (counted)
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
        CsExpression[] arguments = CheapCount.Known(shape)
            ? [Cs.Id(SteppedForm.Stepped).Member(SteppedForm.Sized).Call(), .. comparer]
            : comparer;
        return new TerminalParts(
            [Cs.Local(type, shape.Accumulator, NodeFactory.New(type, arguments))],
            current => [Added(shape, map, current)],
            [.. exit.Answer(map)]);
    }

    // A collection of a derived type may be an IList<T>, and the Select of the reference then has its count.
    private static bool MayBeListed(ChainShape shape) =>
        shape.State is { Kind: UnitKind.CollectionSelect } && shape.Plan.Collection is { IsExact: false };

    private static IEnumerable<CsStatement> Probed(ChainShape shape, TerminalExit exit, CsExpression empty)
    {
        var capacity = Cs.Id(Capacity);
        var source = NodeFactory.Cast(Cs.Type("object"), Cs.Id(ChainShape.ItemsName));
        var type = Cs.Generic("global::System.Collections.Generic.IList", shape.Element(0));
        var none = Cs.Binary(CsOperator.Equal, capacity, Cs.Literal(0));
        yield return Cs.Var(Capacity, Cs.Literal(0));
        yield return Cs.If(
            NodeFactory.Is(source, Cs.DeclarationPattern(type, Listed)),
            Cs.Body(
                Cs.Statement(Cs.Assign(capacity, Cs.Id(Listed).Member("Count"))),
                Cs.If(none, Cs.Body([.. exit.Answer(empty)]))));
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
