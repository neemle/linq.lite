using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A quiet key's set is kept in the carrier where only a figure comes out, so that a later call allocates nothing.
internal static class DistinctKept
{
    private const string Set = "global::System.Collections.Generic.HashSet";

    private const string Counted = "counted";

    private const string Answered = "answered";

    private static readonly HashSet<TerminalKind> Figures =
    [
        TerminalKind.Count, TerminalKind.CountPredicate, TerminalKind.LongCount, TerminalKind.LongCountPredicate,
        TerminalKind.Sum, TerminalKind.SumNumber, TerminalKind.SumSelector,
    ];

    public static bool Figure(ChainShape shape) => Figures.Contains(shape.Plan.Terminal.Kind);

    public static bool Keeps(ChainShape shape, int stage) =>
        shape is { Compact: false, AsksParts: false, SkipsAWrapper: false }
        && shape.Plan.Stages[stage] is { Quiet: true } link
        && !ByteFlags.Applies(shape, stage)
        && (link.Operator == OperatorKind.Distinct
            ? CountsTheSet(shape, stage)
            : ByteFlags.SetTests(link.Operator) && Figure(shape));

    public static bool Applies(ChainShape shape) =>
        shape.Plan.Stages.Length > 0 && Keeps(shape, shape.Plan.Stages.Length - 1)
        && CountsTheSet(shape, shape.Plan.Stages.Length - 1);

    public static ScratchUse Use(ChainShape shape, int stage) =>
        new("kept" + stage, TypeText.Parse(shape.Plan.Stages[stage].TypeArguments[^1]), true);

    public static IEnumerable<CsStatement> Taken(ChainShape shape, IEnumerable<int> stages) =>
        stages.Where(stage => Keeps(shape, stage)).Select(stage => Cs.Local(
            Cs.Generic(Set, Use(shape, stage).Element),
            DistinctForm.Name(stage),
            CarrierScratch.TakenSet(Holder(shape, stage), Use(shape, stage))));

    public static CsStatement[] Sized(int stage, CsExpression[] sized) => sized.Length == 0
        ? []
        : [Cs.Statement(Cs.Id(DistinctForm.Name(stage)).Member("EnsureCapacity").Call(sized))];

    public static CsStatement SizedAtTheFirst(int stage, int capacity)
    {
        var seen = Cs.Id(DistinctForm.Name(stage));
        var first = Cs.Binary(CsOperator.Equal, seen.Member("Count"), Cs.Literal(0));
        return Cs.If(first, Cs.Body(Cs.Statement(seen.Member("EnsureCapacity").Call(Cs.Literal(capacity)))));
    }

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var stage = shape.Plan.Stages.Length - 1;
        var body = new List<CsStatement>();
        FusedLoop.Stages(shape, false, body);
        return
        [
            .. FusedLoop.Over(shape, body),
            NodeFactory.Int(Counted, Cs.Id(DistinctForm.Name(stage)).Member("Count")),
            .. Returns(shape),
            .. exit.Answer(Cs.Id(Counted)),
        ];
    }

    public static TerminalExit Returning(ChainShape shape, TerminalExit exit) => !Held(shape).Any()
        ? exit
        : exit with
        {
            Answer = value =>
            [
                Cs.Block(
                [
                    Cs.Local(TypeText.Parse(shape.Plan.Terminal.ResultType), Answered, value),
                    .. Returns(shape),
                    .. exit.Answer(Cs.Id(Answered)),
                ]),
            ],
        };

    private static bool CountsTheSet(ChainShape shape, int stage) =>
        shape.Plan.Terminal.Kind == TerminalKind.Count && stage == shape.Plan.Stages.Length - 1
        && shape.Plan.Stages[stage].Operator == OperatorKind.Distinct;

    private static IEnumerable<int> Held(ChainShape shape) =>
        Enumerable.Range(0, shape.Stages).Where(stage => Keeps(shape, stage));

    private static IEnumerable<CsStatement> Returns(ChainShape shape) => Held(shape).SelectMany(stage =>
        CarrierScratch.ReturnedSet(Holder(shape, stage), Use(shape, stage), Cs.Id(DistinctForm.Name(stage))));

    private static CsExpression Holder(ChainShape shape, int stage) =>
        TerminalBuilder.Holder(shape, shape.HolderLevel(stage));
}
