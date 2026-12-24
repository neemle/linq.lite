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
        CsStatement[] narrowed = op == OperatorKind.Skip
            ?
            [
                Cs.If(
                    Cs.Binary(CsOperator.GreaterThan, count, Cs.Literal(0)),
                    Cs.Body(Cs.If(Cs.Binary(CsOperator.GreaterThanOrEqual, count, length), emptied), moved)),
            ]
            :
            [
                Cs.If(Cs.Binary(CsOperator.LessThanOrEqual, count, Cs.Literal(0)), emptied),
                Cs.If(Cs.Binary(CsOperator.LessThan, count, length), Cs.Body(moved)),
            ];
        return CarrierRelease.Walk(owner, chain, Level).Concat(narrowed);
    }
}
