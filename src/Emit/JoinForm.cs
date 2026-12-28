using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Join, LeftJoin, GroupJoin: the inner side is grouped as CreateForJoin groups it, at the first outer element.
internal sealed class JoinForm : IStageForm
{
    private const string Sequence = "global::System.Linq.Enumerable";

    public static readonly JoinForm Inner = new(StageKind.FanOut);

    public static readonly JoinForm Grouped = new(StageKind.Inline);

    private JoinForm(StageKind kind) => Kind = kind;

    public StageKind Kind { get; }

    public IEnumerable<CsStatement> Locals(ChainShape shape, int stage) =>
        [Cs.Local(Cs.Nullable(Held(shape, stage)), Name(stage), Cs.Literal(null))];

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body)
    {
        var link = shape.Plan.Stages[stage];
        body.Add(Made(shape, stage));
        var found = Cs.Id("found" + stage);
        var key = Cs.Id(shape.RestLocal(stage, 0)).Call(Cs.Id(current));
        var sought = NodeFactory.NullForgiving(Cs.Id(Name(stage))).Member(GroupingType.Find).Call(key);
        body.Add(Cs.Local(Found(link), "found" + stage, sought));
        var value = "value" + stage;
        if (link.Operator == OperatorKind.GroupJoin)
        {
            var none = NodeFactory.Generic(Sequence, "Empty", TypeText.Parse(link.TypeArguments[1])).Call();
            var members = Cs.Binary(CsOperator.Coalesce, found, none);
            var grouped = Cs.Id(shape.RestLocal(stage, 2)).Call(Cs.Id(current), members);
            body.Add(Cs.Local(shape.Element(stage + 1), value, grouped));
            return value;
        }

        if (link.Operator == OperatorKind.Join)
        {
            body.Add(Cs.If(Cs.Binary(CsOperator.Equal, found, Cs.Literal(null)), Cs.Body(Cs.Continue())));
        }

        CsExpression Paired(CsExpression matched) =>
            Cs.Id(shape.RestLocal(stage, 2)).Call(Cs.Id(current), matched);
        Matched(shape, stage, link.Operator == OperatorKind.LeftJoin, Paired, body);
        return value;
    }

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];

    public static void Matched(
        ChainShape shape,
        int stage,
        bool outer,
        System.Func<CsExpression, CsExpression> paired,
        List<CsStatement> body)
    {
        var found = Cs.Id("found" + stage);
        var elements = Cs.Id("matches" + stage);
        var count = Cs.Id("matched" + stage);
        var at = Cs.Id("at" + stage);
        var missed = Cs.Binary(CsOperator.Equal, found, Cs.Literal(null));
        var held = NodeFactory.NullForgiving(found);
        CsExpression array = held.Member(GroupingType.Elements);
        CsExpression size = held.Member(GroupingType.Size);
        CsExpression read = NodeFactory.Index(elements, at);
        if (outer)
        {
            array = NodeFactory.Conditional(missed, Cs.Literal(null), found.Member(GroupingType.Elements));
            size = NodeFactory.Conditional(missed, Cs.Literal(1), size);
            var none = NodeFactory.NullForgiving(NodeFactory.Default());
            var empty = Cs.Binary(CsOperator.Equal, elements, Cs.Literal(null));
            read = NodeFactory.Conditional(empty, none, read);
        }

        var members = Cs.Array(Member(shape.Plan.Stages[stage]));
        body.Add(Cs.Local(outer ? Cs.Nullable(members) : members, "matches" + stage, array));
        body.Add(Cs.Local(Cs.Type("int"), "matched" + stage, size));
        var made = paired(read);
        var flagged = StageForms.Flagged(shape);
        LoopScopes.Open(body, rest =>
        {
            CsStatement[] walked = [Cs.Local(shape.Element(stage + 1), "value" + stage, made), .. rest];
            var more = Cs.Binary(CsOperator.LessThan, at, count);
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

    private static CsStatement Made(ChainShape shape, int stage)
    {
        var link = shape.Plan.Stages[stage];
        var table = Cs.Id(Name(stage));
        var made = Cs.Id("made" + stage);
        var element = Cs.Id("member" + stage);
        var key = Cs.Id(shape.RestLocal(stage, 1)).Call(element);
        var kept = Cs.Statement(made.Member(GroupingType.Keep).Call(key, element));
        var walked = TypeSpelling.ForEach(
            TypeText.Parse(link.TypeArguments[1]), "member" + stage, Cs.Id(shape.Local(stage)), Cs.Body(kept));
        List<CsStatement> body =
        [
            Cs.Local(Held(shape, stage), "made" + stage, NodeFactory.New(Held(shape, stage), Comparer(shape, stage))),
            walked,
            Cs.Statement(Cs.Assign(table, made)),
        ];
        if (link.Operator == OperatorKind.Join)
        {
            var none = Cs.Binary(CsOperator.Equal, made.Member(GroupingType.Count), Cs.Literal(0));
            body.Add(Cs.If(none, Cs.Body([.. StageForms.LeaveWalk(shape, stage)])));
        }

        if (stage == 0 && shape is { Upstream: null, Plan: { Root: RootKind.Array, Opening: null } })
        {
            var first = NodeFactory.Index(Cs.Id(ChainShape.ItemsName), Cs.Literal(0));
            body.Add(Cs.Statement(Cs.Assign(Cs.Id(FusedLoop.Item), first)));
        }

        return Cs.If(Cs.Binary(CsOperator.Equal, table, Cs.Literal(null)), Cs.Body([.. body]));
    }

    public static CsExpression Comparer(ChainShape shape, int stage) =>
        shape.Plan.Stages[stage].Rest.Length > 3 ? Cs.Id(shape.RestLocal(stage, 3)) : Cs.Literal(null);

    private static CsType Held(ChainShape shape, int stage)
    {
        var arguments = shape.Plan.Stages[stage].TypeArguments.ToList();
        return GroupingType.LookupOf(TypeText.Parse(arguments[2]), TypeText.Parse(arguments[1]));
    }

    private static CsType Member(Stage link) =>
        TypeText.Parse(link.TypeArguments[link.Operator == OperatorKind.RightJoin ? 0 : 1]);

    public static CsType Found(Stage link) =>
        Cs.Nullable(GroupingType.GroupOf(TypeText.Parse(link.TypeArguments[2]), Member(link)));

    private static string Name(int stage) => "table" + stage;
}
