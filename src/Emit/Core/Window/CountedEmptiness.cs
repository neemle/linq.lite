using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// Where counts behind a filter leave System.Linq an empty array, running no lambda: a Take of none, a Skip past one.
internal static class CountedEmptiness
{
    public static IEnumerable<CsExpression> Of(IEnumerable<StageNode> stages, ICollection<CsStatement> bounds)
    {
        CsExpression from = Cs.Literal(0L);
        CsExpression? until = null;
        foreach (var node in stages)
        {
            var count = Cs.Id(node.Local);
            if (CoreWindows.Cuts(node.Operator))
            {
                yield return Cs.Binary(CsOperator.LessThanOrEqual, count, Cs.Literal(0));
                var end = Arithmetic.Sum(from, count);
                until = Bound(bounds, "emptyUntil" + node.Link, until is null ? end : Math("Min").Call(until, end));
            }
            else if (CoreWindows.Folds(node.Operator))
            {
                var moved = Arithmetic.Sum(from, Math("Max").Call(count, Cs.Literal(0)));
                from = Bound(bounds, "emptyFrom" + node.Link, moved);
                if (until is not null)
                {
                    yield return Cs.Binary(CsOperator.GreaterThanOrEqual, from, until);
                }
            }
            else
            {
                from = Cs.Literal(0L);
                until = null;
            }
        }
    }

    private static CsExpression Bound(ICollection<CsStatement> bounds, string name, CsExpression value)
    {
        bounds.Add(Cs.Local(Cs.Type("long"), name, value));
        return Cs.Id(name);
    }

    private static CsExpression Math(string method) =>
        NodeFactory.TypeReference(Cs.Type("global::System.Math")).Member(method);
}
