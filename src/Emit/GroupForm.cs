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
        var key = TypeText.Parse(link.TypeArguments[1]);
        var element = TypeText.Parse(link.TypeArguments[SelectsElements(link.Operator) ? 2 : 0]);
        return [Cs.Var(Table(stage), NodeFactory.New(GroupingType.LookupOf(key, element), comparer))];
    }

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body)
    {
        Collect(shape, stage, current, true, body);
        var value = "value" + stage;
        LoopScopes.Open(body, rest =>
            (new List<CsStatement>(), Walked(shape, stage, [Taken(shape, stage, value), .. rest])));
        return value;
    }

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];

    // Per element the key selector, then the lookup, then the element selector, as Lookup.Create calls them.
    public static void Collect(ChainShape shape, int stage, string current, bool kept, List<CsStatement> body)
    {
        var link = shape.Plan.Stages[stage];
        var key = "key" + stage;
        body.Add(Cs.Var(key, Cs.Id(shape.Local(stage)).Call(Cs.Id(current))));
        var found = Cs.Id(Table(stage)).Member(GroupingType.Get).Call(Cs.Id(key));
        var selects = SelectsElements(link.Operator);
        CsExpression element = selects ? Cs.Id(shape.RestLocal(stage, 0)).Call(Cs.Id(current)) : Cs.Id(current);
        if (kept)
        {
            var group = "group" + stage;
            body.Add(Cs.Var(group, found));
            body.Add(Cs.Statement(Cs.Id(group).Member(GroupingType.Add).Call(element)));
            return;
        }

        body.Add(Cs.Statement(found));
        if (selects)
        {
            body.Add(Cs.Statement(element));
        }
    }

    // Each step moves to the next group first, so a later continue or break leaves the walk in order.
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
        return [Cs.Var("walked" + stage, table.Member(GroupingType.Last)), loop];
    }

    // A result selector is handed the group's own array, cut to its length as Grouping.Trim cuts it.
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
