using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Reverse over a bare array or list: the storage is read directly. A copy is taken only where System.Linq's answer is
// a copy, or where the caller's predicate could write the source while it is walked.
internal static class ReversedRoot
{
    private const string Produced = "produced";

    private static readonly Dictionary<TerminalKind, Func<ChainShape, TerminalExit, IEnumerable<CsStatement>>>
        Bodies = new()
    {
        { TerminalKind.Count, (shape, exit) => exit.Answer(Length(shape)) },
        { TerminalKind.Any, (shape, exit) => exit.Answer(Held(shape)) },
        { TerminalKind.First, Final },
        { TerminalKind.FirstOrDefault, Final },
        { TerminalKind.Last, Leading },
        { TerminalKind.LastOrDefault, Leading },
        { TerminalKind.ElementAt, At },
        { TerminalKind.ElementAtOrDefault, At },
        { TerminalKind.Contains, Searched },
        { TerminalKind.ToList, Listed },
        { TerminalKind.ToArray, Arrayed },
    };

    private static CsExpression Items => Cs.Id(ChainShape.ItemsName);

    public static bool Over(UnitState state) => state is
    {
        Kind: UnitKind.ReversedSequence,
        Source.Kind: UnitKind.ArrayRoot or UnitKind.ListRoot,
    };

    public static bool Applies(ChainShape shape) => !shape.Compact && shape.State is { } state && Over(state);

    public static UnitAnswer? Cell(UnitState state, TerminalKind terminal) =>
        Bodies.ContainsKey(terminal) || BackwardWalk.Walks(terminal)
            ? EmissionWalks.Cell(
                UnitRows.Enumerated[terminal],
                state.Source!.Kind == UnitKind.ArrayRoot ? WalkForm.Array : WalkForm.Enumerator)
            : null;

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit) =>
        Bodies.TryGetValue(shape.Plan.Terminal.Kind, out var body) ? body(shape, exit) : Walked(shape, exit);

    private static CsExpression Length(ChainShape shape) => Items.Member(shape.LengthMember);

    private static CsExpression Held(ChainShape shape) =>
        Cs.Binary(CsOperator.NotEqual, Length(shape), Cs.Literal(0));

    private static CsExpression Last(ChainShape shape) => Arithmetic.Difference(Length(shape), Cs.Literal(1));

    private static IEnumerable<CsStatement> Read(
        ChainShape shape,
        CsExpression found,
        CsExpression position,
        TerminalExit exit) =>
        [Cs.If(found, Cs.Body([.. exit.Answer(NodeFactory.Index(Items, position))])), .. exit.Missing];

    private static IEnumerable<CsStatement> Final(ChainShape shape, TerminalExit exit) =>
        Read(shape, Held(shape), Last(shape), exit);

    private static IEnumerable<CsStatement> Leading(ChainShape shape, TerminalExit exit) =>
        Read(shape, Held(shape), Cs.Literal(0), exit);

    private static IEnumerable<CsStatement> At(ChainShape shape, TerminalExit exit)
    {
        var index = Cs.Id(ElementAtTerminal.IndexName(shape));
        var within = Cs.Binary(
            CsOperator.LessThan, NodeFactory.Unsigned(index), NodeFactory.Unsigned(Length(shape)));
        return Read(shape, within, Arithmetic.Difference(Last(shape), index), exit);
    }

    private static IEnumerable<CsStatement> Searched(ChainShape shape, TerminalExit exit) =>
        exit.Answer(ForeignList.Linq("Contains").Call(Items, Cs.Id(shape.Plan.Terminal.Arguments[0].Name)));

    private static IEnumerable<CsStatement> Listed(ChainShape shape, TerminalExit exit)
    {
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var list = Cs.Id(shape.Accumulator);
        return
        [
            Cs.Local(type, shape.Accumulator, NodeFactory.New(type, Items)),
            Cs.Statement(list.Member("Reverse").Call()),
            .. exit.Answer(list),
        ];
    }

    private static IEnumerable<CsStatement> Arrayed(ChainShape shape, TerminalExit exit)
    {
        var produced = Cs.Id(Produced);
        var reverse = NodeFactory.TypeReference(Cs.Type("global::System.Array")).Member("Reverse");
        return [.. Copied(shape), Cs.Statement(reverse.Call(produced)), .. exit.Answer(produced)];
    }

    // An array may be of a derived element type: Array.Copy reads it where a span over it would refuse.
    private static IEnumerable<CsStatement> Copied(ChainShape shape)
    {
        if (shape.Plan.Root == RootKind.List)
        {
            return [Cs.Var(Produced, Items.Member("ToArray").Call())];
        }

        var copy = NodeFactory.TypeReference(Cs.Type("global::System.Array")).Member("Copy");
        return
        [
            Cs.Var(Produced, NodeFactory.NewArray(shape.Element(shape.TerminalIndex), Length(shape))),
            Cs.Statement(copy.Call(Items, Cs.Id(Produced), Length(shape))),
        ];
    }

    private static IEnumerable<CsStatement> Walked(ChainShape shape, TerminalExit exit)
    {
        if (!BackwardWalk.Calls(shape.Plan.Terminal.Kind))
        {
            return BackwardWalk.Statements(shape, Items, Length(shape), exit);
        }

        var produced = Cs.Id(Produced);
        return [.. Copied(shape), .. BackwardWalk.Statements(shape, produced, produced.Member("Length"), exit)];
    }
}
