using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// DefaultIfEmpty over a bare root, answered as DefaultIfEmptyIterator asks its source: no walk and no iterator.
internal static class DefaultedRoot
{
    private const string Held = "held";

    private static readonly Dictionary<TerminalKind, Func<ChainShape, TerminalExit, IEnumerable<CsStatement>>>
        Bodies = new()
    {
        { TerminalKind.Count, Counted },
        { TerminalKind.Any, (shape, exit) => exit.Answer(Cs.Literal(true)) },
        { TerminalKind.First, (shape, exit) => Ended(shape, exit, Cs.Literal(0)) },
        { TerminalKind.FirstOrDefault, (shape, exit) => Ended(shape, exit, Cs.Literal(0)) },
        { TerminalKind.Last, (shape, exit) => Ended(shape, exit, Final()) },
        { TerminalKind.LastOrDefault, (shape, exit) => Ended(shape, exit, Final()) },
        { TerminalKind.ElementAt, Positioned },
        { TerminalKind.ElementAtOrDefault, Positioned },
        { TerminalKind.Contains, Searched },
        { TerminalKind.ToArray, Arrayed },
        { TerminalKind.ToList, Listed },
    };

    // An array is asked here only behind the choice of its length, by a Select that follows, so for an element.
    private static readonly HashSet<TerminalKind> Elements =
    [
        TerminalKind.First, TerminalKind.FirstOrDefault, TerminalKind.Last, TerminalKind.LastOrDefault,
        TerminalKind.ElementAt, TerminalKind.ElementAtOrDefault,
    ];

    private static CsExpression Items => Cs.Id(ChainShape.ItemsName);

    public static bool Over(UnitState state) =>
        state is { Kind: UnitKind.DefaultedSequence, Source.Kind: UnitKind.ListRoot or UnitKind.ArrayRoot };

    public static UnitAnswer? Cell(UnitState state, TerminalKind terminal)
    {
        var array = state.Source!.Kind == UnitKind.ArrayRoot;
        return Bodies.ContainsKey(terminal) && (!array || Elements.Contains(terminal))
            ? EmissionWalks.Cell(UnitRows.Enumerated[terminal], array ? WalkForm.Array : WalkForm.Enumerator)
            : null;
    }

    public static bool Applies(ChainShape shape) => !shape.Compact && shape.State is { } state && Over(state)
        && Cell(state, shape.Plan.Terminal.Kind) is not null;

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit) =>
    [
        NodeFactory.Int(Held, Items.Member(shape.LengthMember)),
        .. Bodies[shape.Plan.Terminal.Kind](shape, exit),
    ];

    private static CsExpression Value(ChainShape shape) => DefaultIfEmptyForm.Value(shape, shape.Stages - 1);

    private static CsExpression None() => Cs.Binary(CsOperator.Equal, Cs.Id(Held), Cs.Literal(0));

    private static CsExpression Final() => Arithmetic.Difference(Cs.Id(Held), Cs.Literal(1));

    private static IEnumerable<CsStatement> Counted(ChainShape shape, TerminalExit exit) =>
        exit.Answer(NodeFactory.Conditional(None(), Cs.Literal(1), Cs.Id(Held)));

    private static IEnumerable<CsStatement> Ended(ChainShape shape, TerminalExit exit, CsExpression position) =>
    [
        Cs.If(None(), Cs.Body([.. exit.Answer(Value(shape))])),
        .. exit.Answer(NodeFactory.Index(Items, position)),
    ];

    // Past the end the reference gives the default at index zero alone, which only an empty list leaves to it.
    private static IEnumerable<CsStatement> Positioned(ChainShape shape, TerminalExit exit)
    {
        var index = Cs.Id(ElementAtTerminal.IndexName(shape));
        var within = Cs.Binary(
            CsOperator.LessThan, NodeFactory.Unsigned(index), NodeFactory.Unsigned(Cs.Id(Held)));
        yield return Cs.If(within, Cs.Body([.. exit.Answer(NodeFactory.Index(Items, index))]));
        var zero = Cs.Binary(CsOperator.Equal, index, Cs.Literal(0));
        yield return Cs.If(zero, Cs.Body([.. exit.Answer(Value(shape))]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Searched(ChainShape shape, TerminalExit exit)
    {
        var sought = Cs.Id(shape.Plan.Terminal.Arguments[0].Name);
        var none = DefaultIfEmptyForm.Equal(shape, sought, Value(shape));
        yield return Cs.If(None(), Cs.Body([.. exit.Answer(none)]));
        foreach (var statement in exit.Answer(Items.Member("Contains").Call(sought)))
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Arrayed(ChainShape shape, TerminalExit exit)
    {
        var element = shape.Element(shape.TerminalIndex);
        var one = Cs.Id("one");
        CsStatement[] single =
        [
            Cs.Local(TypeSpelling.ArrayOf(element), "one", NodeFactory.NewArray(element, Cs.Literal(1))),
            Cs.Statement(Cs.Assign(NodeFactory.Index(one, Cs.Literal(0)), Value(shape))),
            .. exit.Answer(one),
        ];
        yield return Cs.If(None(), Cs.Body(single));
        foreach (var statement in exit.Answer(Items.Member("ToArray").Call()))
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Listed(ChainShape shape, TerminalExit exit)
    {
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var list = Cs.Id(shape.Accumulator);
        yield return Cs.Local(type, shape.Accumulator, NodeFactory.New(type, Items));
        yield return Cs.If(None(), Cs.Body(Cs.Statement(list.Member("Add").Call(Value(shape)))));
        foreach (var statement in exit.Answer(list))
        {
            yield return statement;
        }
    }
}
