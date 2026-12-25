using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// What stands before the ordering is walked as the chain walks it: into the lookup, then out of its groups.
internal static class GatheredSource
{
    // Only Selects stand behind the GroupBy: the table counts what is gathered, and the sorter's room takes it.
    public static IEnumerable<CsStatement> Counted(OrderedPlan plan, Func<CsExpression, CsExpression> allocate)
    {
        var buffer = Cs.Id(OrderedSource.Buffer);
        var total = Cs.Id(OrderedSource.Count);
        var (prefix, body, current) = Walking(plan);
        var at = NodeFactory.Index(buffer, Cs.Id("at" + plan.Grouped));
        body.Add(Cs.Statement(Cs.Assign(at, Cs.Id(current))));

        // The walk of the groups ends the statements: the buffer is made between the two walks.
        var groups = LoopScopes.Closed(body).After.Count;
        var walk = FusedLoop.Over(prefix, body).ToList();
        var counted = Cs.Id(GroupForm.Table(plan.Grouped)).Member(GroupingType.Count);
        walk.InsertRange(
            walk.Count - groups,
            [Cs.Statement(Cs.Assign(total, counted)), Cs.Statement(Cs.Assign(buffer, allocate(total)))]);
        var none = NodeFactory.NullForgiving(Cs.Literal(null));
        yield return Cs.Local(TypeSpelling.ArrayOf(plan.Element), OrderedSource.Buffer, none);
        yield return Cs.Block([.. walk]);
    }

    public static CsStatement Walked(OrderedPlan plan, Func<string, CsStatement[]> each)
    {
        var (prefix, body, current) = Walking(plan);
        body.AddRange(each(current));
        return Cs.Block([.. FusedLoop.Over(prefix, body)]);
    }

    private static (ChainShape Prefix, List<CsStatement> Body, string Current) Walking(OrderedPlan plan)
    {
        var prefix = plan.Shape.Before(plan.First, TerminalKind.ToArray);
        var body = new List<CsStatement>();
        var current = FusedLoop.Between(prefix, 0..plan.First, FusedLoop.Item, false, body);
        return (prefix, body, current);
    }
}
