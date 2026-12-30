using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Index over a bare or windowed array or list: System.Linq walks it; with no lambda in it the answers are read.
internal static class PairedRoot
{
    private const string Held = "held";
    private const string Produced = "produced";
    private const string At = "at";

    private static readonly Dictionary<TerminalKind, Func<ChainShape, TerminalExit, IEnumerable<CsStatement>>>
        Bodies = new()
    {
        { TerminalKind.Count, (shape, exit) => exit.Answer(Cs.Id(Held)) },
        { TerminalKind.Any, (shape, exit) => exit.Answer(NotEmpty()) },
        { TerminalKind.First, Leading },
        { TerminalKind.FirstOrDefault, Leading },
        { TerminalKind.Last, Final },
        { TerminalKind.LastOrDefault, Final },
        { TerminalKind.ElementAt, Positioned },
        { TerminalKind.ElementAtOrDefault, Positioned },
        { TerminalKind.Single, Only },
        { TerminalKind.SingleOrDefault, Only },
        { TerminalKind.ToArray, Arrayed },
        { TerminalKind.ToList, Listed },
    };

    public static bool Applies(ChainShape shape) =>
        !shape.Compact && shape.Upstream is null && shape.Plan.Root is RootKind.Array or RootKind.List
        && shape.Plan.Stages is [.., { Operator: OperatorKind.Index }] && Read(shape)
        && !shape.Plan.Terminal.Viewed && Bodies.ContainsKey(shape.Plan.Terminal.Kind);

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit) =>
        Sized(shape).Concat(Bodies[shape.Plan.Terminal.Kind](shape, exit));

    private static bool Read(ChainShape shape) => shape.WalksWindow
        ? shape.Plan.Stages.SkipLast(1).All(stage => stage is
        { Origin: null, Viewed: false, Operator: OperatorKind.Skip or OperatorKind.Take })
        : shape.Plan.Stages.Length == 1;

    private static IEnumerable<CsStatement> Sized(ChainShape shape) => shape.WalksWindow
        ? WindowTerminal.Counting(shape, "size", Held)
        : [NodeFactory.Int(Held, Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember))];

    private static CsExpression NotEmpty() => Cs.Binary(CsOperator.NotEqual, Cs.Id(Held), Cs.Literal(0));

    private static CsExpression Item(ChainShape shape, CsExpression position) => shape.WalksWindow
        ? WindowTerminal.Element(WindowTerminal.Offset(position))
        : WindowTerminal.Element(position);

    private static CsExpression Pair(ChainShape shape, CsExpression position) =>
        IndexForm.Pair(shape, shape.Stages - 1, position, Item(shape, position));

    private static IEnumerable<CsStatement> Within(
        ChainShape shape,
        CsExpression test,
        CsExpression position,
        TerminalExit exit) =>
        [Cs.If(test, Cs.Body([.. exit.Answer(Pair(shape, position))])), .. exit.Missing];

    private static IEnumerable<CsStatement> Leading(ChainShape shape, TerminalExit exit) =>
        Within(shape, NotEmpty(), Cs.Literal(0), exit);

    private static IEnumerable<CsStatement> Final(ChainShape shape, TerminalExit exit) =>
        Within(shape, NotEmpty(), Arithmetic.Difference(Cs.Id(Held), Cs.Literal(1)), exit);

    private static IEnumerable<CsStatement> Positioned(ChainShape shape, TerminalExit exit)
    {
        var index = Cs.Id(ElementAtTerminal.IndexName(shape));
        var test = Cs.Binary(CsOperator.LessThan, NodeFactory.Unsigned(index), NodeFactory.Unsigned(Cs.Id(Held)));
        return Within(shape, test, index, exit);
    }

    private static IEnumerable<CsStatement> Only(ChainShape shape, TerminalExit exit)
    {
        var one = Cs.Binary(CsOperator.Equal, Cs.Id(Held), Cs.Literal(1));
        yield return Cs.If(one, Cs.Body([.. exit.Answer(Pair(shape, Cs.Literal(0)))]));
        var none = Cs.Binary(CsOperator.Equal, Cs.Id(Held), Cs.Literal(0));
        yield return Cs.If(none, Cs.Body([.. exit.Missing]));
        yield return Failures.Second(shape);
    }

    private static IEnumerable<CsStatement> Arrayed(ChainShape shape, TerminalExit exit)
    {
        var element = shape.Element(shape.TerminalIndex);
        var none = Cs.Binary(CsOperator.Equal, Cs.Id(Held), Cs.Literal(0));
        yield return Cs.If(none, Cs.Body([.. exit.Answer(EmptyArray.Of(element))]));
        var made = NodeFactory.NewArray(element, Cs.Id(Held));
        yield return Cs.Local(TypeSpelling.ArrayOf(element), Produced, made);
        yield return Filled(shape, Cs.Id(Produced));
        foreach (var statement in exit.Answer(Cs.Id(Produced)))
        {
            yield return statement;
        }
    }

    // The capacity List<T> reaches by Add: none, else the next power of two from four, within the longest array.
    private static IEnumerable<CsStatement> Listed(ChainShape shape, TerminalExit exit)
    {
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var list = Cs.Id(shape.Accumulator);
        var math = NodeFactory.TypeReference(Cs.Type("global::System.Math"));
        var atLeast = NodeFactory.Unsigned(math.Member("Max").Call(Cs.Id(Held), Cs.Literal(4)));
        var rounded = NodeFactory.TypeReference(Cs.Type("global::System.Numerics.BitOperations"))
            .Member("RoundUpToPowerOf2").Call(atLeast);
        var longest = NodeFactory.TypeReference(Cs.Type("global::System.Array")).Member("MaxLength");
        var capped = math.Member("Min").Call(rounded, NodeFactory.Unsigned(longest));
        var none = Cs.Binary(CsOperator.Equal, Cs.Id(Held), Cs.Literal(0));
        var capacity = NodeFactory.Conditional(
            none, Cs.Literal(0), NodeFactory.Unchecked(NodeFactory.Cast(Cs.Type("int"), capped)));
        yield return Cs.Local(type, shape.Accumulator, NodeFactory.New(type, capacity));
        yield return Cs.Statement(ToListNames.Marshal("SetCount").Call(list, Cs.Id(Held)));
        yield return Cs.Local(
            ListBuilderNames.SpanOf(shape.Element(shape.TerminalIndex)),
            Produced,
            ToListNames.Marshal("AsSpan").Call(list));
        yield return Filled(shape, Cs.Id(Produced));
        foreach (var statement in exit.Answer(list))
        {
            yield return statement;
        }
    }

    private static CsStatement Filled(ChainShape shape, CsExpression target)
    {
        var at = Cs.Id(At);
        var more = Cs.Binary(CsOperator.LessThan, at, target.Member("Length"));
        var step = new Values<CsExpression>([Arithmetic.Next(at)]);
        var write = Cs.Statement(Cs.Assign(NodeFactory.Index(target, at), Pair(shape, at)));
        return Cs.For(NodeFactory.Counter(At, Cs.Literal(0)), more, step, Cs.Body(write));
    }
}
