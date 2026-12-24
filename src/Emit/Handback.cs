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
                Cs.Var(Prefix, Rebuilt(shape, owner, stage, chain)),
                .. CarrierRelease.Statements(owner, chain),
                Cs.Return(StandDown.Called(shape, stage, Cs.Id(Prefix), second)),
            ]));
    }

    private static CsExpression Rebuilt(ChainShape shape, ChainShape owner, int links, CsExpression chain)
    {
        CsExpression Holder(int level) => CarrierRelease.Holder(owner, chain, level, Level);
        return Enumerable.Range(0, links).Aggregate(
            NodeFactory.NullForgiving(Holder(1).Member(ChainShape.SourceFieldName)),
            (source, link) => StandDown.Called(
                shape,
                link,
                source,
                Held(owner, link, Holder(owner.HolderLevel(link)))));
    }

    private static CsExpression Held(ChainShape owner, int link, CsExpression holder) => NodeFactory.NullForgiving(
        owner.Holds(link) ? holder.Member(owner.Field(link)) : NodeFactory.Default());
}
