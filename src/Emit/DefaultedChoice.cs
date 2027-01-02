using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// System.Linq's DefaultIfEmpty returns a non-empty array itself, so there the chain answers as without the link.
internal static class DefaultedChoice
{
    public static bool Offered(ChainPlan plan) => plan is { Root: RootKind.Array, Stages.Length: > 1 }
        && plan.Stages[0].Operator is OperatorKind.DefaultIfEmpty or OperatorKind.DefaultIfEmptyValue;

    public static bool Alone(RootKind root, IReadOnlyList<OperatorKind> links) => root == RootKind.Array
        && links is [OperatorKind.DefaultIfEmpty or OperatorKind.DefaultIfEmptyValue];

    public static ChainPlan Rest(ChainPlan plan) => plan with { Stages = [.. plan.Stages.Skip(1)] };

    public static IEnumerable<ChainShape> Without(ChainShape shape) =>
        Offered(shape.Plan) ? [shape.Excluding(0)] : [];

    public static IEnumerable<CsStatement> Choosing(
        ChainShape shape,
        Func<ChainShape, IEnumerable<CsStatement>> answered)
    {
        if (!Offered(shape.Plan))
        {
            return answered(shape);
        }

        var without = shape.Excluding(0).InItsTerminal();
        var length = Cs.Id(ChainShape.ItemsName).Member("Length");
        var held = Cs.Binary(CsOperator.NotEqual, length, Cs.Literal(0));
        return [Cs.If(held, Cs.Body([.. answered(without)])), Cs.Block([.. answered(shape)])];
    }
}
