using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Distinct: the set DistinctIterator builds, with its comparer, or none where its answer is the source's own.
internal sealed class DistinctForm : IStageForm
{
    private const string Set = "global::System.Collections.Generic.HashSet";

    private const int FirstCapacity = 7;

    private static readonly HashSet<TerminalKind> Passing =
        [TerminalKind.First, TerminalKind.FirstOrDefault, TerminalKind.Any];

    private static readonly HashSet<TerminalKind> Collecting =
        [TerminalKind.Count, TerminalKind.ToArray, TerminalKind.ToList];

    public static readonly DistinctForm Instance = new();

    public StageKind Kind => StageKind.Inline;

    public IEnumerable<CsStatement> Locals(ChainShape shape, int stage)
    {
        if (Passes(shape, stage))
        {
            return [];
        }

        var set = Held(shape, stage);
        if (!Collects(shape, stage))
        {
            return [Cs.Local(Cs.Nullable(set), Name(stage), Cs.Literal(null))];
        }

        CsExpression[] sized = stage == 0
            ? [Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember)]
            : [];
        return [Cs.Local(set, Name(stage), NodeFactory.New(set, [.. sized, .. Compared(shape, stage)]))];
    }

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body)
    {
        if (Passes(shape, stage))
        {
            return current;
        }

        var set = Cs.Id(Name(stage));
        var added = Collects(shape, stage) ? set : NodeFactory.NullForgiving(set);
        var add = added.Member("Add").Call(Cs.Id(current));
        var repeated = Cs.If(Cs.Unary(CsOperator.Not, add), Cs.Body(Cs.Continue()));
        if (Collects(shape, stage))
        {
            body.Add(repeated);
            return current;
        }

        CsExpression[] given = [Cs.Literal(FirstCapacity), .. Compared(shape, stage)];
        var made = NodeFactory.New(Held(shape, stage), given);
        var first = Cs.Binary(CsOperator.Equal, set, Cs.Literal(null));
        body.Add(Cs.If(first, Cs.Body(Cs.Statement(Cs.Assign(set, made)))));
        body.Add(repeated);
        return current;
    }

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];

    // First passes a Select or a further Distinct by; Contains passes only further Distincts.
    private static bool Passes(ChainShape shape, int stage) =>
        (Passing.Contains(shape.Plan.Terminal.Kind)
            && shape.Plan.Stages.Skip(stage + 1).All(link =>
                link.Operator is OperatorKind.Select or OperatorKind.Distinct or OperatorKind.DistinctComparer))
        || (shape.Plan.Terminal.Kind == TerminalKind.Contains
            && shape.Plan.Stages.Skip(stage + 1).All(link => link.Operator == OperatorKind.Distinct));

    private static bool Collects(ChainShape shape, int stage) =>
        stage == shape.Plan.Stages.Length - 1 && Collecting.Contains(shape.Plan.Terminal.Kind);

    private static CsExpression[] Compared(ChainShape shape, int stage) =>
        shape.Plan.Stages[stage].ArgumentKind == ArgumentKind.Comparer ? [Cs.Id(shape.Local(stage))] : [];

    private static CsType Held(ChainShape shape, int stage) =>
        Cs.Generic(Set, TypeText.Parse(shape.Plan.Stages[stage].TypeArguments[0]));

    private static string Name(int stage) => "seen" + stage;
}
