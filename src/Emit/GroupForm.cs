using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// GroupBy: the walk before the link fills the lookup, and the rest of the chain walks its groups in insertion order.
internal sealed class GroupForm : IStageForm
{
    public static readonly GroupForm Instance = new();

    public StageKind Kind => StageKind.Inline;

    public static bool Is(OperatorKind op) => op is OperatorKind.GroupBy or OperatorKind.GroupByElement
        or OperatorKind.GroupByResult or OperatorKind.GroupByElementResult;

    public static bool SelectsElements(OperatorKind op) =>
        op is OperatorKind.GroupByElement or OperatorKind.GroupByElementResult;

    public static bool SelectsResults(OperatorKind op) =>
        op is OperatorKind.GroupByResult or OperatorKind.GroupByElementResult;

    public static string Table(int stage) => "table" + stage;

    public IEnumerable<CsStatement> Locals(ChainShape shape, int stage)
    {
        var link = shape.Plan.Stages[stage];
        var compared = link.Rest.ToList().FindIndex(argument => argument.Kind == ArgumentKind.Comparer);
        CsExpression comparer = compared < 0 ? Cs.Literal(null) : Cs.Id(shape.RestLocal(stage, compared));
        var (key, element) = Grouped(link);
        var table = GroupingType.LookupOf(key, element);
        return [Cs.Local(table, Table(stage), NodeFactory.New(table, comparer))];
    }

    private static (CsType Key, CsType Element) Grouped(Stage link) =>
        (TypeText.Parse(link.TypeArguments[1]),
            TypeText.Parse(link.TypeArguments[SelectsElements(link.Operator) ? 2 : 0]));

    private static CsType Group(Stage link)
    {
        var (key, element) = Grouped(link);
        return GroupingType.GroupOf(key, element);
    }

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body)
    {
        Collect(shape, stage, current, true, body);
        var value = "value" + stage;
        LoopScopes.Open(body, rest => (
            new List<CsStatement>(),
            [.. StageForms.Rewalk(shape), .. Walked(shape, stage, [Taken(shape, stage, value), .. rest])]));
        return value;
    }

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];

    public static void Collect(ChainShape shape, int stage, string current, bool kept, List<CsStatement> body)
    {
        var link = shape.Plan.Stages[stage];
        var key = "key" + stage;
        body.Add(Cs.Local(Grouped(link).Key, key, Cs.Id(shape.Local(stage)).Call(Cs.Id(current))));
        var found = Cs.Id(Table(stage)).Member(GroupingType.Get).Call(Cs.Id(key));
        var selects = SelectsElements(link.Operator);
        CsExpression element = selects ? Cs.Id(shape.RestLocal(stage, 0)).Call(Cs.Id(current)) : Cs.Id(current);
        if (kept)
        {
            var group = "group" + stage;
            body.Add(Cs.Local(Group(link), group, found));
            body.Add(Cs.Statement(Cs.Id(group).Member(GroupingType.Add).Call(element)));
            return;
        }

        body.Add(Cs.Statement(found));
        if (selects)
        {
            body.Add(Cs.Statement(element));
        }
    }

    public static List<CsStatement> Walked(ChainShape shape, int stage, IReadOnlyList<CsStatement> body)
    {
        var table = Cs.Id(Table(stage));
        var walked = Cs.Id("walked" + stage);
        var at = Cs.Id("at" + stage);
        var moved = Cs.Statement(Cs.Assign(
            walked, NodeFactory.NullForgiving(walked).Member(GroupingType.Next)));
        var loop = Cs.For(
            NodeFactory.Counter("at" + stage, Cs.Literal(0)),
            Cs.Binary(CsOperator.LessThan, at, table.Member(GroupingType.Count)),
            new Values<CsExpression>([Arithmetic.Next(at)]),
            Cs.Body([moved, .. body]));
        var first = Cs.Nullable(Group(shape.Plan.Stages[stage]));
        return [Cs.Local(first, "walked" + stage, table.Member(GroupingType.Last)), loop];
    }

    public static CsStatement Taken(ChainShape shape, int stage, string value)
    {
        var link = shape.Plan.Stages[stage];
        var group = NodeFactory.NullForgiving(Cs.Id("walked" + stage));
        if (!SelectsResults(link.Operator))
        {
            return Cs.Local(shape.Element(stage + 1), value, group);
        }

        var selector = Cs.Id(shape.RestLocal(stage, SelectsElements(link.Operator) ? 1 : 0));
        var trimmed = group.Member(GroupingType.Trimmed).Call();
        return Cs.Local(shape.Element(stage + 1), value, selector.Call(group.Member(GroupingType.Key), trimmed));
    }
}
