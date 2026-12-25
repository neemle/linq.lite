using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A Dictionary of the cheap count, unwalked at zero; over pairs only an ICollection<T> says a count, and 0 is walked.
internal static class ToDictionaryTerminal
{
    private const string Capacity = "capacity";

    private const string Listed = "probed";

    private const string First = "firstSize";

    private const string Second = "secondSize";

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var map = Cs.Id(shape.Accumulator);
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var comparer = ToHashSetTerminal.Comparers(shape);
        var (counted, finding) = Sizing(shape, exit, NodeFactory.New(type, comparer));
        CsExpression[] arguments = counted ? [Cs.Id(Capacity), .. comparer] : comparer;
        foreach (var statement in finding)
        {
            yield return statement;
        }

        yield return Cs.Local(type, shape.Accumulator, NodeFactory.New(type, arguments));
        var walked = SegmentWalk.Over(shape, shape.Stages, false, current => [Added(shape, map, current)]);
        foreach (var statement in walked.Concat(exit.Answer(map)))
        {
            yield return statement;
        }
    }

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

    // What declares the capacity ahead of the map, and leaves with the empty map; nothing where no count is read.
    private static (bool Counted, IEnumerable<CsStatement> Finding) Sizing(
        ChainShape shape,
        TerminalExit exit,
        CsExpression empty)
    {
        if (TerminalForms.TakesKeyValuePairs(shape.Plan.Terminal))
        {
            return shape.State is { IsCollection: true } ? (true, Counting(shape, null, empty)) : (false, []);
        }

        return MayBeListed(shape) ? (true, Probed(shape, exit, empty))
            : shape.Segmented ? (true, Summed(shape, exit, empty))
            : CheapCount.Known(shape) ? (true, Counting(shape, exit, empty))
            : (false, []);
    }

    private static IEnumerable<CsStatement> Counting(ChainShape shape, TerminalExit? unwalked, CsExpression empty)
    {
        var (counting, whole) = CheapCount.Of(shape);
        var capacity = Cs.Id(Capacity);
        yield return Cs.Var(Capacity, Cs.Literal(0));
        yield return Cs.Block([.. counting, Cs.Statement(Cs.Assign(capacity, whole))]);
        if (unwalked is not null)
        {
            var none = Cs.Binary(CsOperator.Equal, capacity, Cs.Literal(0));
            yield return Cs.If(none, Cs.Body([.. unwalked.Answer(empty)]));
        }
    }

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

    // The wrapper over another collection counts before it walks. TryGetNonEnumeratedCount makes its calls, but beside
    // an item it would also read the Count of a collection that is no ICollection<T>, which the wrapper does not.
    private static IEnumerable<CsStatement> Summed(ChainShape shape, TerminalExit exit, CsExpression empty)
    {
        var capacity = Cs.Id(Capacity);
        var source = Wrapping.Root(shape);
        var items = NodeFactory.Cast(Cs.Type("object"), Cs.Id(ChainShape.ItemsName));
        CsExpression known;
        CsExpression total;
        if (Wrapping.Concatenates(shape))
        {
            var second = Counts(Wrapping.Operand(shape), Second);
            known = Cs.Binary(CsOperator.AndAlso, Counts(source, First), second);
            total = NodeFactory.Checked(Cs.Binary(CsOperator.Add, Cs.Id(First), Cs.Id(Second)));
        }
        else
        {
            var plain = Cs.DeclarationPattern(Cs.Type("global::System.Collections.ICollection"), "_");
            var untyped = Cs.Unary(CsOperator.Not, NodeFactory.Is(items, plain));
            var typed = NodeFactory.Is(items, Cs.DeclarationPattern(Wrapping.Of("ICollection", shape), "_"));
            known = Cs.Binary(
                CsOperator.AndAlso, Cs.Binary(CsOperator.OrElse, typed, untyped), Counts(source, First));
            total = Wrapping.One(shape, Cs.Id(First));
        }

        yield return Cs.Var(Capacity, Cs.Literal(0));
        yield return Cs.If(
            known,
            Cs.Body(
                Cs.Statement(Cs.Assign(capacity, total)),
                Cs.If(Cs.Binary(CsOperator.Equal, capacity, Cs.Literal(0)), Cs.Body([.. exit.Answer(empty)])),
                Cs.If(
                    Cs.Binary(CsOperator.LessThan, capacity, Cs.Literal(0)),
                    Cs.Body(Cs.Statement(Cs.Assign(capacity, Cs.Literal(0)))))));
    }

    private static CsExpression Counts(CsExpression source, string name) => ForeignList
        .Linq("TryGetNonEnumeratedCount")
        .Call(source, NodeFactory.Out(NodeFactory.Declaration(Cs.Type("int"), name)));

    public static CsStatement Added(ChainShape shape, CsExpression map, string current)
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
