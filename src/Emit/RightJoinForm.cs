using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// RightJoin walks the inner side: its first element is read, then the chain is grouped, then the walk goes on.
internal sealed class RightJoinForm : IStageForm
{
    private const string Enumerator = "global::System.Collections.Generic.IEnumerator";

    public static readonly RightJoinForm Instance = new();

    private static readonly HashSet<OperatorKind> Ahead =
    [
        OperatorKind.Where, OperatorKind.WhereIndexed, OperatorKind.Select, OperatorKind.SelectIndexed,
        OperatorKind.Skip, OperatorKind.Take,
    ];

    private static readonly HashSet<OperatorKind> Behind =
    [
        OperatorKind.Where, OperatorKind.WhereIndexed, OperatorKind.Select, OperatorKind.SelectIndexed,
        OperatorKind.TakeWhile, OperatorKind.TakeWhileIndexed, OperatorKind.SkipWhile,
        OperatorKind.SkipWhileIndexed, OperatorKind.Index,
    ];

    public StageKind Kind => StageKind.FanOut;

    public IEnumerable<CsStatement> Locals(ChainShape shape, int stage)
    {
        var arguments = shape.Plan.Stages[stage].TypeArguments.ToList();
        var held = GroupingType.LookupOf(TypeText.Parse(arguments[2]), TypeText.Parse(arguments[0]));
        return [Cs.Var(Table(stage), NodeFactory.New(held, JoinForm.Comparer(shape, stage)))];
    }

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body)
    {
        var table = Cs.Id(Table(stage));
        var key = Cs.Id(shape.RestLocal(stage, 0)).Call(Cs.Id(current));
        body.Add(Cs.Statement(table.Member(GroupingType.Keep).Call(key, Cs.Id(current))));
        var value = "value" + stage;
        LoopScopes.Open(body, rest => (new List<CsStatement>(), Sought(shape, stage, rest)));
        return value;
    }

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];

    // Skip, Take and the other links System.Linq would answer over the grouped or the joined rows are not rebuilt.
    public static int? Refused(List<OperatorKind> links)
    {
        var joined = links.IndexOf(OperatorKind.RightJoin);
        if (joined < 0)
        {
            return null;
        }

        if (links.Take(joined).Any(op => !Ahead.Contains(op)))
        {
            return joined;
        }

        var behind = links.FindIndex(joined + 1, op => !Behind.Contains(op));
        return behind >= 0 ? behind : null;
    }

    // An empty array a Take or a Range handed on still joins: a chain without a carrier is System.Linq's call.
    public static bool OutlivesAnEmptyArray(ChainShape shape) =>
        shape.Plan.Stages.Any(stage => stage.Operator == OperatorKind.RightJoin) && EmptyArray.Applies(shape);

    public static CsStatement[] Walked(ChainShape shape, CsStatement[] walk)
    {
        var found = Enumerable.Range(0, shape.Stages)
            .Where(stage => shape.Plan.Stages[stage].Operator == OperatorKind.RightJoin)
            .ToList();
        if (found.Count == 0)
        {
            return walk;
        }

        var stage = found[0];
        var element = TypeText.Parse(shape.Plan.Stages[stage].TypeArguments[1]);
        var cursor = Cs.Id(Cursor(stage));
        var taken = Cs.Local(
            Cs.Generic(Enumerator, element), Cursor(stage), Cs.Id(shape.Local(stage)).Member("GetEnumerator").Call());
        var moved = cursor.Member("MoveNext").Call();
        return [Cs.Using(taken, Cs.Body(Cs.If(moved, Cs.Body(walk))))];
    }

    private static List<CsStatement> Sought(ChainShape shape, int stage, List<CsStatement> rest)
    {
        var cursor = Cs.Id(Cursor(stage));
        var sought = Cs.Id("sought" + stage);
        var key = Cs.Id(shape.RestLocal(stage, 1)).Call(sought);
        List<CsStatement> body =
        [
            Cs.Var("sought" + stage, cursor.Member("Current")),
            Cs.Var("found" + stage, Cs.Id(Table(stage)).Member(GroupingType.Find).Call(key)),
        ];
        CsExpression Paired(CsExpression matched) => Cs.Id(shape.RestLocal(stage, 2)).Call(matched, sought);
        JoinForm.Matched(shape, stage, true, Paired, body);
        body.AddRange(rest);
        var (loop, after) = LoopScopes.Closed(body);
        return [Cs.DoWhile(Cs.Body([.. loop, .. after]), cursor.Member("MoveNext").Call())];
    }

    private static string Table(int stage) => "table" + stage;

    private static string Cursor(int stage) => "joined" + stage;
}
