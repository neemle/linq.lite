using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Skip and Take over a generated root move its bounds at the call, as the reference: no count is held for later.
internal static class RootNarrowing
{
    private const string Count = "count";
    private const string Level = "level";

    public static IEnumerable<CsMethod> Members(
        ChainShape shape,
        CsType type,
        CsExpression[] skipped,
        CsExpression[] taken) => Enumerable.Range(0, shape.Plan.Stages.Length)
        .Where(shape.Narrows)
        .Select(stage => shape.Plan.Stages[stage].Operator)
        .Distinct()
        .Select(op => RootItems.Method(
            type,
            op.ToString(),
            [new CsParameter(Cs.Int, Count)],
            Cs.Return(NodeFactory.New(type, op == OperatorKind.Skip ? skipped : taken))));

    public static IEnumerable<CsStatement> Statements(
        ChainShape shape,
        ChainShape owner,
        int stage,
        string argument,
        CsExpression chain)
    {
        var source = CarrierRelease.Holder(owner, chain, 1, Level).Member(ChainShape.SourceFieldName);
        var length = source.Member(RootItems.Length);
        var count = Cs.Id(argument);
        var op = shape.Plan.Stages[stage].Operator;
        var emptied = Cs.Body(
            [.. CarrierRelease.Statements(owner, chain), Cs.Return(EmptyArray.Result(shape, stage))]);
        var moved = Cs.Statement(Cs.Assign(source, source.Member(op.ToString()).Call(count)));
        var positive = Cs.Binary(CsOperator.GreaterThan, count, Cs.Literal(0));
        var inside = Cs.Binary(CsOperator.LessThan, count, length);
        // A kept count moves no bound under the switch: the size-optimised body reads it.
        CsExpression? off = shape.Keeps(stage) ? Cs.Unary(CsOperator.Not, StandDown.On) : null;
        CsExpression While(CsExpression test) => off is null ? test : Cs.Binary(CsOperator.AndAlso, off, test);
        CsStatement[] narrowed = op == OperatorKind.Skip
            ?
            [
                Cs.If(
                    While(positive),
                    Cs.Body(Cs.If(Cs.Binary(CsOperator.GreaterThanOrEqual, count, length), emptied), moved)),
            ]
            :
            [
                Cs.If(Cs.Binary(CsOperator.LessThanOrEqual, count, Cs.Literal(0)), emptied),
                Cs.If(While(inside), Cs.Body(moved)),
            ];
        return CarrierRelease.Walk(owner, chain, Level).Concat(narrowed);
    }

    // The counts a form of the size-optimised body takes from the bounds: the same narrowing, on its own copy.
    public static IEnumerable<CsStatement> Applied(ChainShape shape)
    {
        var items = DeadSkip.Held(shape);
        var length = items.Member(RootItems.Length);
        foreach (var stage in Enumerable.Range(0, shape.Plan.Stages.Length).Where(shape.Moves))
        {
            var count = Cs.Id(shape.Local(stage));
            var op = shape.Plan.Stages[stage].Operator;
            var inside = Cs.Binary(CsOperator.LessThan, count, length);
            var bounded = op == OperatorKind.Skip ? NodeFactory.Conditional(inside, count, length) : count;
            var test = op == OperatorKind.Skip ? Cs.Binary(CsOperator.GreaterThan, count, Cs.Literal(0)) : inside;
            var narrowed = items.Member(op.ToString()).Call(bounded);
            yield return Cs.If(test, Cs.Body(Cs.Statement(Cs.Assign(items, narrowed))));
        }
    }
}
