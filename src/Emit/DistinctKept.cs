using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Count over a last Distinct of a quiet element: the set is kept, so that a later call allocates nothing.
internal static class DistinctKept
{
    private const string Counted = "counted";

    public static bool Keeps(ChainShape shape, int stage) =>
        shape is { Compact: false, AsksParts: false, SkipsAWrapper: false }
        && shape.Plan.Terminal.Kind == TerminalKind.Count
        && stage == shape.Plan.Stages.Length - 1
        && shape.Plan.Stages[stage] is { Operator: OperatorKind.Distinct, Quiet: true }
        && !ByteFlags.Applies(shape, stage);

    public static bool Applies(ChainShape shape) =>
        shape.Plan.Stages.Length > 0 && Keeps(shape, shape.Plan.Stages.Length - 1);

    public static ScratchUse Use(ChainShape shape, int stage) =>
        new("kept" + stage, TypeText.Parse(shape.Plan.Stages[stage].TypeArguments[0]), true);

    public static IEnumerable<CsStatement> Locals(ChainShape shape, int stage, CsType set, CsExpression[] sized)
    {
        var seen = DistinctForm.Name(stage);
        yield return Cs.Local(set, seen, CarrierScratch.TakenSet(Holder(shape, stage), Use(shape, stage)));
        if (sized.Length > 0)
        {
            yield return Cs.Statement(Cs.Id(seen).Member("EnsureCapacity").Call(sized));
        }
    }

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var stage = shape.Plan.Stages.Length - 1;
        var seen = Cs.Id(DistinctForm.Name(stage));
        var body = new List<CsStatement>();
        FusedLoop.Stages(shape, false, body);
        return
        [
            .. FusedLoop.Over(shape, body),
            NodeFactory.Int(Counted, seen.Member("Count")),
            .. CarrierScratch.ReturnedSet(Holder(shape, stage), Use(shape, stage), seen),
            .. exit.Answer(Cs.Id(Counted)),
        ];
    }

    private static CsExpression Holder(ChainShape shape, int stage) =>
        TerminalBuilder.Holder(shape, shape.HolderLevel(stage));
}
