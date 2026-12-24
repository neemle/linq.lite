using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Union and UnionBy: after the source the second sequence runs the same set test and the same rest of the body.
internal sealed class UnionForm : IStageForm
{
    private const string Set = "global::System.Collections.Generic.HashSet";

    private const int FirstCapacity = 7;

    // UnionIterator fills a set of no capacity for these answers; its walk makes one of seven at the first element.
    private static readonly HashSet<TerminalKind> Collecting =
        [TerminalKind.Count, TerminalKind.ToArray, TerminalKind.ToList];

    public static readonly UnionForm Instance = new();

    public StageKind Kind => StageKind.MultiSource;

    public IEnumerable<CsStatement> Locals(ChainShape shape, int stage)
    {
        var set = Held(shape, stage);
        if (Keyed(shape, stage))
        {
            var made = NodeFactory.New(set, Cs.Literal(FirstCapacity), Comparer(shape, stage));
            return [Cs.Local(set, Name(stage), made)];
        }

        if (!Collecting.Contains(shape.Plan.Terminal.Kind))
        {
            return [Cs.Local(Cs.Nullable(set), Name(stage), Cs.Literal(null))];
        }

        // A lone null would not tell the comparer from a sequence to copy.
        CsExpression[] given = shape.Plan.Stages[stage].Rest.Length == 0 ? [] : [Comparer(shape, stage)];
        return [Cs.Local(set, Name(stage), NodeFactory.New(set, given))];
    }

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body)
    {
        var element = shape.Element(stage + 1);
        var tested = Tested(shape, stage, current);
        var operand = Cs.Id(shape.Local(stage));
        LoopScopes.Open(body, rest =>
        {
            CsStatement[] walked = [.. tested, .. rest];
            var second = TypeSpelling.ForEach(element, current, operand, Cs.Body(walked));
            return ([.. walked], [second]);
        });
        return current;
    }

    public IEnumerable<CsStatement> Finally(ChainShape shape, int stage) => [];

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];

    private static List<CsStatement> Tested(ChainShape shape, int stage, string current)
    {
        var set = Cs.Id(Name(stage));
        List<CsStatement> tested = [];
        CsExpression added = set;
        CsExpression key = Cs.Id(current);
        if (Keyed(shape, stage))
        {
            key = Cs.Id(shape.RestLocal(stage, 0)).Call(key);
        }
        else if (!Collecting.Contains(shape.Plan.Terminal.Kind))
        {
            var made = NodeFactory.New(Held(shape, stage), Cs.Literal(FirstCapacity), Comparer(shape, stage));
            var first = Cs.Binary(CsOperator.Equal, set, Cs.Literal(null));
            tested.Add(Cs.If(first, Cs.Body(Cs.Statement(Cs.Assign(set, made)))));
            added = NodeFactory.NullForgiving(set);
        }

        var repeated = Cs.Unary(CsOperator.Not, added.Member("Add").Call(key));
        tested.Add(Cs.If(repeated, Cs.Body(Cs.Continue())));
        return tested;
    }

    private static bool Keyed(ChainShape shape, int stage) =>
        shape.Plan.Stages[stage].Operator == OperatorKind.UnionBy;

    private static CsExpression Comparer(ChainShape shape, int stage)
    {
        var at = shape.Plan.Stages[stage].Rest.ToList().FindIndex(argument => argument.Kind == ArgumentKind.Comparer);
        return at < 0 ? Cs.Literal(null) : Cs.Id(shape.RestLocal(stage, at));
    }

    private static CsType Held(ChainShape shape, int stage) =>
        Cs.Generic(Set, TypeText.Parse(shape.Plan.Stages[stage].TypeArguments.Last()));

    private static string Name(int stage) => "united" + stage;
}
