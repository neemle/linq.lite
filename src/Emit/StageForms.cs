using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Each link's form; leaving is a break, flagged under an inner loop; a later walk over groups has not left.
internal static class StageForms
{
    public const string Left = "walkLeft";

    private static readonly Dictionary<OperatorKind, IStageForm> Rows = new()
    {
        { OperatorKind.Where, LambdaForm.Instance },
        { OperatorKind.Select, LambdaForm.Instance },
        { OperatorKind.WhereIndexed, LambdaForm.Instance },
        { OperatorKind.SelectIndexed, LambdaForm.Instance },
        { OperatorKind.Skip, PassedForm.Instance },
        { OperatorKind.Take, PassedForm.Instance },
        { OperatorKind.TakeRange, PassedForm.Instance },
        { OperatorKind.SkipLast, PassedForm.Instance },
        { OperatorKind.TakeLast, PassedForm.Instance },
        { OperatorKind.Append, PassedForm.Instance },
        { OperatorKind.Prepend, PassedForm.Instance },
        { OperatorKind.Concat, PassedForm.Instance },
        { OperatorKind.TakeWhile, WhileForm.Taking },
        { OperatorKind.TakeWhileIndexed, WhileForm.Taking },
        { OperatorKind.SkipWhile, WhileForm.Skipping },
        { OperatorKind.SkipWhileIndexed, WhileForm.Skipping },
        { OperatorKind.Index, IndexForm.Instance },
        { OperatorKind.Cast, ConversionForm.Converting },
        { OperatorKind.OfType, ConversionForm.Testing },
        { OperatorKind.Zip, ZipForm.Instance },
        { OperatorKind.ZipSelector, ZipForm.Instance },
        { OperatorKind.Zip3, ZipForm.Instance },
        { OperatorKind.SelectManyResult, SelectManyForm.Instance },
        { OperatorKind.SelectManyResultIndexed, SelectManyForm.Instance },
        { OperatorKind.Join, JoinForm.Inner },
        { OperatorKind.LeftJoin, JoinForm.Inner },
        { OperatorKind.GroupJoin, JoinForm.Grouped },
        { OperatorKind.RightJoin, RightJoinForm.Instance },
        { OperatorKind.Union, UnionForm.Instance },
        { OperatorKind.UnionBy, UnionForm.Instance },
        { OperatorKind.Distinct, DistinctForm.Instance },
        { OperatorKind.DistinctComparer, DistinctForm.Instance },
        { OperatorKind.Chunk, ChunkForm.Instance },
        { OperatorKind.DefaultIfEmpty, DefaultIfEmptyForm.Instance },
        { OperatorKind.DefaultIfEmptyValue, DefaultIfEmptyForm.Instance },
        { OperatorKind.Reverse, PassedForm.Instance },
        { OperatorKind.SelectMany, SelectManyForm.Instance },
        { OperatorKind.SelectManyIndexed, SelectManyForm.Instance },
        { OperatorKind.Except, SetForm.Excepting },
        { OperatorKind.ExceptBy, SetForm.Excepting },
        { OperatorKind.Intersect, SetForm.Intersecting },
        { OperatorKind.IntersectBy, SetForm.Intersecting },
        { OperatorKind.DistinctBy, DistinctByForm.Instance },
        { OperatorKind.Order, PassedForm.Instance },
        { OperatorKind.OrderDescending, PassedForm.Instance },
        { OperatorKind.OrderBy, PassedForm.Instance },
        { OperatorKind.OrderByDescending, PassedForm.Instance },
        { OperatorKind.ThenBy, PassedForm.Instance },
        { OperatorKind.ThenByDescending, PassedForm.Instance },
        { OperatorKind.OrderedSkip, PassedForm.Instance },
        { OperatorKind.OrderedTake, PassedForm.Instance },
        { OperatorKind.GroupBy, GroupForm.Instance },
        { OperatorKind.GroupByElement, GroupForm.Instance },
        { OperatorKind.GroupByResult, GroupForm.Instance },
        { OperatorKind.GroupByElementResult, GroupForm.Instance },
        { OperatorKind.FannedTake, TakeForm.Instance },
    };

    public static IStageForm Of(OperatorKind op) => Rows[op];

    public static IEnumerable<CsStatement> LeaveWalk(ChainShape shape, int stage) =>
        FansOut(shape, stage) ? [Cs.Statement(Cs.Assign(Cs.Id(Left), Cs.Literal(true))), Cs.Break()] : [Cs.Break()];

    public static IEnumerable<CsStatement> Locals(ChainShape shape, int from)
    {
        var stages = Enumerable.Range(from, shape.Stages - from);
        var locals = stages.Where(stage => !ReadsASecond(shape, stage))
            .Concat(stages.Where(stage => ReadsASecond(shape, stage)).Reverse())
            .SelectMany(stage => Of(shape.Plan.Stages[stage].Operator).Locals(shape, stage));
        var headed = DistinctKept.Taken(shape, stages).Concat(locals);
        return Flagged(shape)
            ? headed.Prepend(Cs.Local(Cs.Type("bool"), Left, Cs.Literal(false)))
            : headed;
    }

    public static IEnumerable<CsStatement> Rewalk(ChainShape shape) =>
        Flagged(shape) ? [Cs.Statement(Cs.Assign(Cs.Id(Left), Cs.Literal(false)))] : [];

    public static CsStatement OutOfTheInnerLoop() => Cs.If(Cs.Id(Left), Cs.Body(Cs.Break()));

    private static bool ReadsASecond(ChainShape shape, int stage) =>
        Of(shape.Plan.Stages[stage].Operator).Kind == StageKind.SecondCursor;

    public static bool Flagged(ChainShape shape) => Enumerable.Range(0, shape.Stages)
        .Any(stage => Leaves(shape.Plan.Stages[stage].Operator) && FansOut(shape, stage));

    private static bool Leaves(OperatorKind op) =>
        op is OperatorKind.TakeWhile or OperatorKind.TakeWhileIndexed
        or OperatorKind.Zip or OperatorKind.ZipSelector or OperatorKind.Zip3 or OperatorKind.Join
        or OperatorKind.FannedTake;

    public static bool FansOut(ChainShape shape, int stage) => Enumerable.Range(0, stage)
        .Any(link => Of(shape.Plan.Stages[link].Operator).Kind == StageKind.FanOut);
}
