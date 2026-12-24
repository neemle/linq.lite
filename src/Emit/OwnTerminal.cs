using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A bare collection that answers from its own members, which the reference reaches later or enumerates it instead.
internal static class OwnTerminal
{
    private static readonly Dictionary<TerminalKind, Func<ChainShape, IEnumerable<CsStatement>>> OfExact = new()
    {
        { TerminalKind.Count, shape => [Cs.Return(Size(shape))] },
        { TerminalKind.Any, Closed(CheapLengthTerminal.Statements) },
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
        { TerminalKind.Min, Closed(CodeUnitTerminal.Statements) },
        { TerminalKind.Max, Closed(CodeUnitTerminal.Statements) },
    };

    private static readonly Dictionary<TerminalKind, Func<ChainShape, IEnumerable<CsStatement>>> OfView = new()
    {
        { TerminalKind.Single, Closed(ListedTerminal.Single) },
        { TerminalKind.SingleOrDefault, Closed(ListedTerminal.Single) },
    };

    private static readonly Dictionary<TerminalKind, Func<ChainShape, IEnumerable<CsStatement>>> OfDeclared = new()
    {
        { TerminalKind.ElementAt, Closed(ListedTerminal.At) },
        { TerminalKind.ElementAtOrDefault, Closed(ElementAtTerminal.Indexed) },
        { TerminalKind.Single, Closed(ListedTerminal.Single) },
        { TerminalKind.SingleOrDefault, Closed(ListedTerminal.Single) },
    };

    private static readonly Dictionary<TerminalKind, Func<ChainShape, IEnumerable<CsStatement>>> OfCells = new()
    {
        { TerminalKind.Count, shape => [Cs.Return(Size(shape))] },
        { TerminalKind.Any, Closed(CheapLengthTerminal.Statements) },
        { TerminalKind.ToArray, Closed(GridLoop.ToArray) },
        { TerminalKind.ToList, Closed(GridLoop.ToList) },
        { TerminalKind.ElementAt, Closed(GridLoop.At) },
        { TerminalKind.ElementAtOrDefault, Closed(GridLoop.At) },
    };

    // Over a list of a derived element only the non-generic ICollection is left to say a count.
    private static readonly Dictionary<TerminalKind, Func<ChainShape, IEnumerable<CsStatement>>> OfViewed = new()
    {
        { TerminalKind.Count, shape => [Cs.Return(Cs.Id(ChainShape.ItemsName).Member("Count"))] },
        { TerminalKind.Any, Closed(CheapLengthTerminal.Statements) },
    };

    private static readonly Dictionary<TerminalKind, Func<ChainShape, IEnumerable<CsStatement>>> None = [];

    public static bool Answers(ChainPlan plan) =>
        CountedTerminal.Answered(plan) || Table(plan).ContainsKey(plan.Terminal.Kind) || IsLongSize(plan);

    public static IEnumerable<CsStatement> Statements(ChainShape shape) =>
        IsLongSize(shape.Plan) ? LongSize(shape)
            : CountedTerminal.Answered(shape.Plan) ? CountedTerminal.Statements(shape)
            : Table(shape.Plan).TryGetValue(shape.Plan.Terminal.Kind, out var answer) ? answer(shape)
            : TerminalBuilder.Answered(shape);

    private static bool IsLongSize(ChainPlan plan) =>
        plan.Terminal.Kind == TerminalKind.LongCount
        && plan.Collection is { } root
        && (plan.Opening is { } opening ? opening is { Method: "Cast", Converts: false } : IsFramework(root));

    private static bool IsFramework(CollectionRoot root) =>
        root.Walk is CollectionWalk.Immutable or CollectionWalk.Segment or CollectionWalk.Index
        || root is { Walk: CollectionWalk.Enumerator, IsExact: true };

    private static IEnumerable<CsStatement> LongSize(ChainShape shape) =>
        shape.Plan.Collection!.Walk is CollectionWalk.Immutable or CollectionWalk.Segment
            ? BoxedLoop.Length(shape)
            : [Cs.Return(Size(shape))];

    private static Dictionary<TerminalKind, Func<ChainShape, IEnumerable<CsStatement>>> Table(ChainPlan plan) =>
        plan switch
        {
            { Root: RootKind.List, Collection: null, Terminal.Viewed: true } => OfViewed,
            { Root: RootKind.Listed, Collection.IsExact: true } => OfView,
            { Root: RootKind.Listed, Collection.IsOpen: true } => OfDeclared,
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
