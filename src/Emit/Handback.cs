using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A chain that has a carrier goes back to System.Linq: its links are called again over what the carrier holds.
internal static class Handback
{
    private const string Prefix = "prefix";

    private const string Level = "level";

    private static readonly TerminalKind[] Counting = [TerminalKind.Count, TerminalKind.ToList];

    public static IEnumerable<CsStatement> Link(
        ChainShape shape,
        ChainShape owner,
        int stage,
        string argument,
        CsExpression chain)
    {
        if (shape.Plan.Stages[stage].OperandRoot != RootKind.List)
        {
            yield break;
        }

        var second = Cs.Id(argument);
        var foreign = Cs.Binary(
            CsOperator.NotEqual,
            second.Member("GetType").Call(),
            NodeFactory.TypeOf(shape.Delegate(stage)));
        yield return Cs.If(
            foreign,
            Cs.Body(
            [
                .. CarrierRelease.Walk(owner, chain, Level),
                Cs.Var(Prefix, Rebuilt(owner, stage, level => CarrierRelease.Holder(owner, chain, level, Level))),
                .. CarrierRelease.Statements(owner, chain),
                Cs.Return(StandDown.Called(shape, stage, Cs.Id(Prefix), second)),
            ]));
    }

    public static IEnumerable<CsStatement> Terminal(
        ChainShape shape,
        Func<int, CsExpression> holder,
        IEnumerable<CsStatement> released)
    {
        if (!MayPassTheRange(shape))
        {
            yield break;
        }

        var root = NodeFactory.Cast(Cs.Type("long"), WrappedTerminal.Length(shape));
        var stages = Enumerable.Range(0, shape.TerminalIndex).ToList();
        var parts = stages.Where(shape.IsSequence).Select(link => WrappedTerminal.OperandLength(shape, link))
            .Append(Cs.Literal(stages.Count(stage => IsItem(shape, stage))));
        var most = parts.Aggregate(root, (sum, part) => Cs.Binary(CsOperator.Add, sum, part));
        yield return Cs.If(
            Cs.Binary(CsOperator.GreaterThan, most, Cs.Literal(int.MaxValue)),
            Cs.Body(
            [
                Cs.Var(Prefix, Rebuilt(shape, shape.TerminalIndex, holder)),
                .. released,
                Cs.Return(StandDown.Called(shape, Cs.Id(Prefix))),
            ]));
    }

    private static bool MayPassTheRange(ChainShape shape)
    {
        var stages = Enumerable.Range(0, shape.TerminalIndex).ToList();
        var concat = stages.FindIndex(shape.IsSequence);
        var items = stages.Count(stage => IsItem(shape, stage));
        return Counting.Contains(shape.Plan.Terminal.Kind) && concat >= 0
            && (stages.FindLastIndex(stage => IsItem(shape, stage)) > concat
                || items > WrappedTerminal.ItemsThatAlwaysFit);
    }

    private static bool IsItem(ChainShape shape, int stage) =>
        shape.Plan.Stages[stage].ArgumentKind == ArgumentKind.Item;

    private static CsExpression Rebuilt(ChainShape owner, int links, Func<int, CsExpression> holder) =>
        Enumerable.Range(0, links).Aggregate(
            NodeFactory.NullForgiving(holder(1).Member(ChainShape.SourceFieldName)),
            (source, link) => StandDown.Called(
                owner,
                link,
                source,
                Held(owner, link, holder(owner.HolderLevel(link)))));

    private static CsExpression Held(ChainShape owner, int link, CsExpression holder) => NodeFactory.NullForgiving(
        owner.Holds(link) ? holder.Member(owner.Field(link)) : NodeFactory.Default());
}
