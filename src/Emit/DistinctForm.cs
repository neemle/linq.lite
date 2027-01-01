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

    private static readonly HashSet<TerminalKind> Positioned =
    [
        TerminalKind.First, TerminalKind.FirstOrDefault, TerminalKind.Any, TerminalKind.ElementAt,
        TerminalKind.ElementAtOrDefault,
    ];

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

        if (ByteFlags.Applies(shape, stage))
        {
            return ByteFlags.Locals(stage);
        }

        var set = Held(shape, stage);
        if (!Collects(shape, stage))
        {
            return [Cs.Local(Cs.Nullable(set), Name(stage), Cs.Literal(null))];
        }

        CsExpression[] sized = stage == 0 ? [Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember)]
            : ReadsAWindow(shape, stage) ? [WindowTerminal.Width(shape)]
            : [];
        return DistinctKept.Keeps(shape, stage) ? DistinctKept.Locals(shape, stage, set, sized)
            : [Cs.Local(set, Name(stage), NodeFactory.New(set, [.. sized, .. Compared(shape, stage)]))];
    }

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body)
    {
        if (Passes(shape, stage))
        {
            return current;
        }

        if (ByteFlags.Applies(shape, stage))
        {
            ByteFlags.Step(shape, stage, Cs.Id(current), body);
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
        CsStatement[] kept = [Cs.If(first, Cs.Body(Cs.Statement(Cs.Assign(set, made)))), repeated];
        body.AddRange(Asks(shape, stage, set) is { } asked ? [Cs.If(asked, Cs.Body(kept))] : kept);
        return current;
    }

    private static bool ReadsAWindow(ChainShape shape, int stage) =>
        shape is { WalksWindow: true, WindowGroup: { } window }
        && window.Links.SequenceEqual(Enumerable.Range(0, stage))
        && !window.Links.Any(shape.Dropped);

    private static CsExpression? Asks(ChainShape shape, int stage, CsExpression set) =>
        AsksTheFirst(shape, stage) ? Placed(shape, set)
        : !shape.BehindPartition && Searches(shape, stage) ? AnySet(Given(shape, stage))
        : null;

    private static bool AsksTheFirst(ChainShape shape, int stage) =>
        shape.ScanTarget is not null
        && Positioned.Contains(shape.Plan.Terminal.Kind)
        && Later(shape, stage).All(at => HandsOn(shape.Plan.Stages[at].Operator));

    private static bool HandsOn(OperatorKind link) =>
        link is OperatorKind.Select or OperatorKind.Distinct or OperatorKind.DistinctComparer;

    private static bool Searches(ChainShape shape, int stage) =>
        shape.Plan.Terminal.Kind == TerminalKind.Contains
        && Later(shape, stage).Prepend(stage).All(at =>
            shape.Plan.Stages[at].Operator is OperatorKind.Distinct or OperatorKind.DistinctComparer);

    private static CsExpression[] Given(ChainShape shape, int stage) =>
        [.. Later(shape, stage).Prepend(stage).SelectMany(at => Compared(shape, at))];

    private static CsExpression AnySet(CsExpression[] comparers) => comparers
        .Select(comparer => Cs.Binary(CsOperator.NotEqual, comparer, Cs.Literal(null)))
        .Aggregate((any, next) => Cs.Binary(CsOperator.OrElse, any, next));

    private static CsExpression Placed(ChainShape shape, CsExpression set) => Cs.Binary(
        CsOperator.OrElse,
        Cs.Binary(CsOperator.NotEqual, Cs.Id(shape.ScanTarget!), Cs.Literal(0)),
        Cs.Binary(CsOperator.NotEqual, set, Cs.Literal(null)));

    private static IEnumerable<int> Later(ChainShape shape, int stage) =>
        Enumerable.Range(stage + 1, shape.Plan.Stages.Length - stage - 1).Where(at => !shape.Dropped(at));

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) =>
        DistinctKept.Keeps(shape, stage) ? [DistinctKept.Use(shape, stage)] : [];

    private static bool Passes(ChainShape shape, int stage) =>
        !shape.BehindPartition
        && ((Passing.Contains(shape.Plan.Terminal.Kind)
                && Later(shape, stage).All(at => HandsOn(shape.Plan.Stages[at].Operator)))
            || (Searches(shape, stage) && Given(shape, stage).Length == 0));

    private static bool Collects(ChainShape shape, int stage) =>
        stage == shape.LastKept && Collecting.Contains(shape.Plan.Terminal.Kind);

    private static CsExpression[] Compared(ChainShape shape, int stage) =>
        shape.Plan.Stages[stage].ArgumentKind == ArgumentKind.Comparer ? [Cs.Id(shape.Local(stage))] : [];

    private static CsType Held(ChainShape shape, int stage) =>
        Cs.Generic(Set, TypeText.Parse(shape.Plan.Stages[stage].TypeArguments[0]));

    public static string Name(int stage) => "seen" + stage;
}
