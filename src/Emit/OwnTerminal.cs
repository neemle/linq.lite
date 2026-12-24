using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A bare collection that is no ICollection<T>: the reference enumerates it even to copy it, its own members do not.
internal static class OwnTerminal
{
    private static readonly Dictionary<TerminalKind, Func<ChainShape, IEnumerable<CsStatement>>> OfExact = new()
    {
        { TerminalKind.ToArray, _ => Own("ToArray") },
        { TerminalKind.ToList, Closed(GrownToListTerminal.Statements) },
        { TerminalKind.Contains, TerminalBuilder.Answered },
    };

    private static readonly Dictionary<TerminalKind, Func<ChainShape, IEnumerable<CsStatement>>> OfText = new()
    {
        { TerminalKind.Count, shape => [Cs.Return(Size(shape))] },
        { TerminalKind.Any, Closed(CheapLengthTerminal.Statements) },
        { TerminalKind.ToArray, _ => Own("ToCharArray") },
        { TerminalKind.ToList, Closed(GrownToListTerminal.Statements) },
        { TerminalKind.Contains, shape => Own("Contains", Cs.Id(shape.Plan.Terminal.Arguments[0].Name)) },
        { TerminalKind.First, Closed(AtEndTerminal.Front) },
        { TerminalKind.FirstOrDefault, Closed(AtEndTerminal.Front) },
        { TerminalKind.Last, Closed(AtEndTerminal.Closed) },
        { TerminalKind.LastOrDefault, Closed(AtEndTerminal.Closed) },
        { TerminalKind.ElementAt, Closed(ElementAtTerminal.Indexed) },
        { TerminalKind.ElementAtOrDefault, Closed(ElementAtTerminal.Indexed) },
    };

    private static readonly Dictionary<TerminalKind, Func<ChainShape, IEnumerable<CsStatement>>> OfView = new()
    {
        { TerminalKind.Single, Closed(ListedTerminal.Single) },
        { TerminalKind.SingleOrDefault, Closed(ListedTerminal.Single) },
    };

    private static readonly Dictionary<TerminalKind, Func<ChainShape, IEnumerable<CsStatement>>> OfCells = new()
    {
        { TerminalKind.Count, shape => [Cs.Return(Size(shape))] },
        { TerminalKind.Any, Closed(CheapLengthTerminal.Statements) },
        { TerminalKind.ToArray, Closed(GridLoop.ToArray) },
        { TerminalKind.ToList, Closed(GridLoop.ToList) },
    };

    private static readonly Dictionary<TerminalKind, Func<ChainShape, IEnumerable<CsStatement>>> None = [];

    public static bool Answers(ChainPlan plan) => Table(plan).ContainsKey(plan.Terminal.Kind);

    public static IEnumerable<CsStatement> Statements(ChainShape shape) =>
        Table(shape.Plan).TryGetValue(shape.Plan.Terminal.Kind, out var answer)
            ? answer(shape)
            : TerminalBuilder.Answered(shape);

    private static Dictionary<TerminalKind, Func<ChainShape, IEnumerable<CsStatement>>> Table(ChainPlan plan) =>
        plan switch
        {
            { Root: RootKind.Listed, Collection.IsExact: true } => OfView,
            { Collection.Walk: CollectionWalk.Index } => OfText,
            { Opening: { Method: "Cast" } } => OfCells,
            { Collection: { Walk: CollectionWalk.Enumerator, IsExact: true, HoldsCount: false } } => OfExact,
            _ => None,
        };

    private static Func<ChainShape, IEnumerable<CsStatement>> Closed(
        Func<ChainShape, TerminalExit, IEnumerable<CsStatement>> body) =>
        shape => body(shape, TerminalExit.Of(shape));

    private static CsExpression Size(ChainShape shape) =>
        Cs.Id(ChainShape.ItemsName).Member(shape.Plan.Collection!.Size);

    private static IEnumerable<CsStatement> Own(string member, params CsExpression[] arguments) =>
        [Cs.Return(Cs.Id(ChainShape.ItemsName).Member(member).Call(arguments))];
}
