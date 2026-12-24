using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The form of each link; leaving the walk is a break, with a flag where an inner loop stands around it.
internal static class StageForms
{
    private const string Left = "walkLeft";

    private static readonly Dictionary<OperatorKind, IStageForm> Rows = new()
    {
        { OperatorKind.Where, LambdaForm.Instance },
        { OperatorKind.Select, LambdaForm.Instance },
        { OperatorKind.WhereIndexed, LambdaForm.Instance },
        { OperatorKind.SelectIndexed, LambdaForm.Instance },
        { OperatorKind.Skip, PassedForm.Instance },
        { OperatorKind.Take, PassedForm.Instance },
        { OperatorKind.TakeRange, PassedForm.Instance },
        { OperatorKind.Append, PassedForm.Instance },
        { OperatorKind.Prepend, PassedForm.Instance },
        { OperatorKind.Concat, PassedForm.Instance },
        { OperatorKind.TakeWhile, WhileForm.Taking },
        { OperatorKind.TakeWhileIndexed, WhileForm.Taking },
        { OperatorKind.SkipWhile, WhileForm.Skipping },
        { OperatorKind.SkipWhileIndexed, WhileForm.Skipping },
        { OperatorKind.Index, IndexForm.Instance },
        { OperatorKind.Zip, ZipForm.Instance },
        { OperatorKind.Distinct, DistinctForm.Instance },
        { OperatorKind.Chunk, ChunkForm.Instance },
        { OperatorKind.DefaultIfEmpty, DefaultIfEmptyForm.Instance },
        { OperatorKind.DefaultIfEmptyValue, DefaultIfEmptyForm.Instance },
        { OperatorKind.Reverse, PassedForm.Instance },
        { OperatorKind.SelectMany, SelectManyForm.Instance },
        { OperatorKind.SelectManyIndexed, SelectManyForm.Instance },
    };

    public static IStageForm Of(OperatorKind op) => Rows[op];

    public static IEnumerable<CsStatement> LeaveWalk(ChainShape shape, int stage) =>
        FansOut(shape, stage) ? [Cs.Statement(Cs.Assign(Cs.Id(Left), Cs.Literal(true))), Cs.Break()] : [Cs.Break()];

    public static IEnumerable<CsStatement> Locals(ChainShape shape, int from)
    {
        var stages = Enumerable.Range(from, shape.Stages - from);
        var locals = stages.SelectMany(stage => Of(shape.Plan.Stages[stage].Operator).Locals(shape, stage));
        return Flagged(shape)
            ? locals.Prepend(Cs.Local(Cs.Type("bool"), Left, Cs.Literal(false)))
            : locals;
    }

    public static IReadOnlyList<CsStatement> Finally(ChainShape shape) =>
    [
        .. Enumerable.Range(0, shape.Stages).Reverse()
            .SelectMany(stage => Of(shape.Plan.Stages[stage].Operator).Finally(shape, stage)),
    ];

    public static CsStatement OutOfTheInnerLoop() => Cs.If(Cs.Id(Left), Cs.Body(Cs.Break()));

    // Only a link behind an inner loop that ends the walk needs the flag.
    public static bool Flagged(ChainShape shape) => Enumerable.Range(0, shape.Stages)
        .Any(stage => Leaves(shape.Plan.Stages[stage].Operator) && FansOut(shape, stage));

    private static bool Leaves(OperatorKind op) =>
        op is OperatorKind.TakeWhile or OperatorKind.TakeWhileIndexed or OperatorKind.Zip;

    public static bool FansOut(ChainShape shape, int stage) => Enumerable.Range(0, stage)
        .Any(link => Of(shape.Plan.Stages[link].Operator).Kind == StageKind.FanOut);
}
