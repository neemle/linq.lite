using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Builder = System.Func<
    LinqLite.Emit.ChainShape,
    int,
    Neemle.CSharpComposer.Model.CsExpression,
    Neemle.CSharpComposer.Model.CsExpression,
    System.Collections.Generic.IEnumerable<Neemle.CSharpComposer.Model.CsStatement>>;

namespace LinqLite.Emit;

internal static class TailAccept
{
    private const string Accumulator = "_acc";

    private static readonly Dictionary<TerminalEmission, Builder> Terminals = new()
    {
        { TerminalEmission.FusedCountPredicate, Predicated },
        { TerminalEmission.FusedAnyPredicate, Predicated },
        { TerminalEmission.FusedAllPredicate, Predicated },
        { TerminalEmission.AnyCheapLength, Stopping },
        { TerminalEmission.AnyFirstPass, Stopping },
        { TerminalEmission.FirstFound, Stopping },
        { TerminalEmission.FirstOrDefaultFound, Stopping },
        { TerminalEmission.LastFromEnd, Stored },
        { TerminalEmission.LastOrDefaultFromEnd, Stored },
        { TerminalEmission.LastAtEnd, Stored },
        { TerminalEmission.LastOrDefaultAtEnd, Stored },
        { TerminalEmission.LastFullScan, Stored },
        { TerminalEmission.LastOrDefaultFullScan, Stored },
        { TerminalEmission.FirstMatch, Matched },
        { TerminalEmission.FirstOrDefaultMatch, Matched },
        { TerminalEmission.LastMatch, Matched },
        { TerminalEmission.LastOrDefaultMatch, Matched },
        { TerminalEmission.SingleElement, Matched },
        { TerminalEmission.SingleOrDefaultElement, Matched },
        { TerminalEmission.SingleMatch, Matched },
        { TerminalEmission.SingleOrDefaultMatch, Matched },
        { TerminalEmission.ElementAtIndexed, Stopping },
        { TerminalEmission.ElementAtOrDefaultIndexed, Stopping },
        { TerminalEmission.ElementAtCounted, Stopping },
        { TerminalEmission.ElementAtOrDefaultCounted, Stopping },
        { TerminalEmission.ContainsValue, Contained },
    };

    public static IEnumerable<CsStatement> Statements(ChainShape shape, int stage, bool last)
    {
        var call = NodeFactory.NullForgiving(NodeFactory.This().Member(shape.Field(stage))).Call(Cs.Id("item"));
        var filtering = Filtering(shape, stage);
        if (filtering)
        {
            yield return Cs.If(Cs.Unary(CsOperator.Not, call), Cs.Body(Continue(shape)));
        }

        if (TailSeek.Owns(shape, stage))
        {
            foreach (var counting in TailSeek.Count())
            {
                yield return counting;
            }
        }

        var value = filtering ? Cs.Id("item") : call;
        var rest = last ? Terminal(shape, stage, call, value) : Intermediate(shape, stage, value);
        foreach (var statement in rest)
        {
            yield return statement;
        }
    }

    public static CsStatement Continue(ChainShape shape) => shape.Stops ? Cs.Return(Cs.Literal(true)) : Cs.Return();

    private static bool Filtering(ChainShape shape, int stage) =>
        shape.Plan.Stages[stage].Operator == OperatorKind.Where;

    private static IEnumerable<CsStatement> Intermediate(ChainShape shape, int stage, CsExpression value) =>
        TailKeep.Keeps(shape, stage) ? TailKeep.Accept() : Push(shape, stage, value);

    private static IEnumerable<CsStatement> Push(ChainShape shape, int stage, CsExpression value)
    {
        var sink = NodeFactory.NullForgiving(NodeFactory.This().Member("_sink"));
        var pushed = !Filtering(shape, stage) && shape.NeedsCast(stage) ? Widen(shape, stage, value) : value;
        var accept = sink.Member(SourceInterfaces.Accept).Call(pushed);
        yield return shape.Stops ? Cs.Return(accept) : Cs.Statement(accept);
    }

    private static IEnumerable<CsStatement> Terminal(
        ChainShape shape,
        int stage,
        CsExpression call,
        CsExpression value) =>
        shape.Emission is { } emission && Terminals.TryGetValue(emission, out var build)
            ? build(shape, stage, call, value)
            : Accumulating(shape, stage, call, value);

    private static IEnumerable<CsStatement> Stopping(
        ChainShape shape,
        int stage,
        CsExpression call,
        CsExpression value) =>
        TailStop.Statements(shape, Filtering(shape, stage), call, value);

    private static IEnumerable<CsStatement> Predicated(
        ChainShape shape,
        int stage,
        CsExpression call,
        CsExpression value) =>
        TailPredicate.Statements(shape, value);

    private static IEnumerable<CsStatement> Stored(
        ChainShape shape,
        int stage,
        CsExpression call,
        CsExpression value) =>
        TailStore.Statements(value);

    private static IEnumerable<CsStatement> Contained(
        ChainShape shape,
        int stage,
        CsExpression call,
        CsExpression value) =>
        TailContains.Statements(shape, value);

    private static IEnumerable<CsStatement> Matched(
        ChainShape shape,
        int stage,
        CsExpression call,
        CsExpression value) =>
        TailMatch.Statements(shape, value);

    private static IEnumerable<CsStatement> Accumulating(
        ChainShape shape,
        int stage,
        CsExpression call,
        CsExpression value)
    {
        var self = NodeFactory.This();
        var filtering = Filtering(shape, stage);
        var accumulator = self.Member(Accumulator);
        switch (shape.Plan.Terminal.Kind)
        {
            case TerminalKind.Count:
                if (!filtering)
                {
                    yield return Cs.Statement(call);
                }

                yield return Add(accumulator, Cs.Literal(1));
                break;
            case TerminalKind.Sum:
                yield return Add(accumulator, filtering && shape.NeedsCast(stage) ? Narrow(value) : value);
                break;
            default:
                yield return Cs.Var("value", value);
                yield return Cs.Statement(Cs.Assign(Slot(shape, self), Cs.Id("value")));
                yield return Cs.Statement(Cs.PostIncrement(accumulator));
                break;
        }
    }

    private static CsExpression Widen(ChainShape shape, int stage, CsExpression value) =>
        NodeFactory.Cast(TypeText.Parse(shape.SignatureText(stage + 1)), NodeFactory.Cast(Cs.Type("object"), value));

    private static CsExpression Narrow(CsExpression value) =>
        NodeFactory.Cast(Cs.Type("int"), NodeFactory.Cast(Cs.Type("object"), NodeFactory.NullForgiving(value)));

    public static CsStatement Add(CsExpression accumulator, CsExpression addend) =>
        Cs.Statement(Cs.Assign(accumulator, NodeFactory.Checked(Cs.Binary(CsOperator.Add, accumulator, addend))));

    private static CsExpression Slot(ChainShape shape, CsExpression self)
    {
        if (TailTerminal.Buffered(shape))
        {
            return NodeFactory.Index(NodeFactory.NullForgiving(self.Member("_buffer")), self.Member(Accumulator));
        }

        var list = NodeFactory.NullForgiving(self.Member("_list"));
        return NodeFactory.Index(ToListNames.Marshal("AsSpan").Call(list), self.Member(Accumulator));
    }
}
