using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// SkipLast behind a link: System.Linq's Skip(0) returns that link's iterator, so none taken is the chain without it.
internal static class FromEndChoice
{
    public static bool Offered(ChainPlan plan, int stage) => plan.Stages.Take(stage).All(Iterates);

    public static int? Of(ChainShape shape) => Enumerable.Range(1, Math.Max(shape.Plan.Stages.Length - 1, 0))
        .Where(stage => shape.Plan.Stages[stage].Origin == OperatorKind.SkipLast)
        .Select(stage => (int?)stage)
        .FirstOrDefault();

    public static IEnumerable<ChainShape> Without(ChainShape shape) =>
        Of(shape) is { } link ? [shape.Excluding(link)] : [];

    public static IEnumerable<CsStatement> Choosing(
        ChainShape shape,
        Func<ChainShape, IEnumerable<CsStatement>> answered)
    {
        if (Of(shape) is not { } link)
        {
            return answered(shape);
        }

        var without = shape.Excluding(link).InItsTerminal();
        var end = Cs.Id(shape.Local(link)).Member("End").Member("Value");
        var none = Cs.Binary(CsOperator.Equal, end, Cs.Literal(0));
        return
        [
            Cs.If(
                none,
                Cs.Body([.. DeadSkip.Read(without), .. answered(without)]),
                Cs.Block([.. DeadSkip.Read(shape), .. answered(shape)])),
        ];
    }

    private static bool Iterates(Stage stage) => stage is
    {
        Origin: null, Consumed: null, Viewed: false, Upcast: false,
        Operator: OperatorKind.Where or OperatorKind.Select or OperatorKind.Skip or OperatorKind.Take
    };
}
