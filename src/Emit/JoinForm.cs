using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The joins over keys that are never null: ToLookup at the first outer element is the lookup their iterators make.
internal sealed class JoinForm : IStageForm
{
    private const string Lookup = "global::System.Linq.ILookup";

    private const string Listed = "global::System.Collections.Generic.IList";

    public static readonly JoinForm Inner = new(StageKind.FanOut);

    public static readonly JoinForm Grouped = new(StageKind.Inline);

    private JoinForm(StageKind kind) => Kind = kind;

    public StageKind Kind { get; }

    public IEnumerable<CsStatement> Locals(ChainShape shape, int stage) =>
        [Cs.Local(Cs.Nullable(Held(shape, stage)), Name(stage), Cs.Literal(null))];

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body)
    {
        var link = shape.Plan.Stages[stage];
        var table = Cs.Id(Name(stage));
        body.Add(Made(shape, stage, table));
        var key = Cs.Id(shape.RestLocal(stage, 0)).Call(Cs.Id(current));
        var matching = NodeFactory.Index(NodeFactory.NullForgiving(table), key);
        var value = "value" + stage;
        if (link.Operator == OperatorKind.GroupJoin)
        {
            var grouped = Cs.Id(shape.RestLocal(stage, 2)).Call(Cs.Id(current), matching);
            body.Add(Cs.Local(shape.Element(stage + 1), value, grouped));
            return value;
        }

        Fanned(shape, stage, current, matching, body);
        return value;
    }

    public IEnumerable<CsStatement> Finally(ChainShape shape, int stage) => [];

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];

    private static CsStatement Made(ChainShape shape, int stage, CsExpression table)
    {
        var link = shape.Plan.Stages[stage];
        CsExpression comparer = link.Rest.Length > 3 ? Cs.Id(shape.RestLocal(stage, 3)) : Cs.Literal(null);
        var made = ForeignList.Linq("ToLookup")
            .Call(Cs.Id(shape.Local(stage)), Cs.Id(shape.RestLocal(stage, 1)), comparer);
        List<CsStatement> body = [Cs.Statement(Cs.Assign(table, made))];
        if (link.Operator == OperatorKind.Join)
        {
            var none = Cs.Binary(CsOperator.Equal, table.Member("Count"), Cs.Literal(0));
            body.Add(Cs.If(none, Cs.Body([.. StageForms.LeaveWalk(shape, stage)])));
        }

        return Cs.If(Cs.Binary(CsOperator.Equal, table, Cs.Literal(null)), Cs.Body([.. body]));
    }

    // One pass per match; a left join passes once with the default where the key has none.
    private static void Fanned(
        ChainShape shape,
        int stage,
        string current,
        CsExpression matching,
        List<CsStatement> body)
    {
        var link = shape.Plan.Stages[stage];
        var element = TypeText.Parse(link.TypeArguments[1]);
        var matches = Cs.Id("matches" + stage);
        var count = Cs.Id("matched" + stage);
        var at = Cs.Id("at" + stage);
        var listed = Cs.Generic(Listed, element);
        body.Add(Cs.Local(listed, "matches" + stage, NodeFactory.Cast(listed, matching)));
        body.Add(Cs.Local(Cs.Type("int"), "matched" + stage, matches.Member("Count")));
        var left = link.Operator == OperatorKind.LeftJoin;
        var none = Cs.Binary(CsOperator.Equal, count, Cs.Literal(0));
        CsExpression read = NodeFactory.Index(matches, at);
        if (left)
        {
            read = NodeFactory.Conditional(none, NodeFactory.NullForgiving(NodeFactory.Default()), read);
        }

        var passes = left ? NodeFactory.Conditional(none, Cs.Literal(1), count) : (CsExpression)count;
        var made = Cs.Id(shape.RestLocal(stage, 2)).Call(Cs.Id(current), read);
        var flagged = StageForms.FansOut(shape, shape.Stages);
        LoopScopes.Open(body, rest =>
        {
            CsStatement[] walked = [Cs.Local(shape.Element(stage + 1), "value" + stage, made), .. rest];
            var more = Cs.Binary(CsOperator.LessThan, at, passes);
            var step = new Values<CsExpression>([Arithmetic.Next(at)]);
            var counter = NodeFactory.Counter("at" + stage, Cs.Literal(0));
            List<CsStatement> inner = [Cs.For(counter, more, step, Cs.Body(walked))];
            if (flagged)
            {
                inner.Add(StageForms.OutOfTheInnerLoop());
            }

            return (inner, []);
        });
    }

    private static CsType Held(ChainShape shape, int stage)
    {
        var arguments = shape.Plan.Stages[stage].TypeArguments.ToList();
        return Cs.Generic(Lookup, TypeText.Parse(arguments[2]), TypeText.Parse(arguments[1]));
    }

    private static string Name(int stage) => "table" + stage;
}
