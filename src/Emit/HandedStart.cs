using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A link behind a Concat that handed on one side starts the carrier with it alone: null before it is an empty part.
internal static class HandedStart
{
    private const string Array = "array";

    private const string Listed = "listed";

    private const int Root = -1;

    public static bool Covers(ChainShape shape) => HandedOn.Walks(shape)
        && shape is { Layered: false, Upstream: null, LeavesIndexedLists: false }
        && !(shape.Opened && shape.Plan.TypeParameters.Length > 0)
        && shape.Plan.Root is RootKind.Array or RootKind.List
        && shape.Plan.Stages.Any(IsConcat) && shape.Plan.Stages.All(Enumerates);

    public static bool Applies(ChainShape shape, int stage) => stage > 0 && Covers(shape)
        && stage >= shape.FirstWrapper
        && !shape.Plan.Stages.Take(stage).Any(link => link.ArgumentKind == ArgumentKind.Item);

    public static IEnumerable<CsStatement> Statements(
        ChainShape shape,
        int stage,
        string argument,
        CsExpression slot,
        Func<CsExpression, CsExpression> shared)
    {
        if (shape.IsChecked(stage))
        {
            yield return ArgumentChecks.Rejected(argument);
        }

        var source = Cs.Id(shape.SourceName(stage));
        var element = TypeText.ErasedType(shape.SignatureText(stage));
        if (ArrayAt(shape, stage) is { } array)
        {
            var type = TypeSpelling.Leading(TypeSpelling.ArrayOf(element));
            var given = NodeFactory.Is(source, Cs.DeclarationPattern(type, Array));
            CsExpression[] tests = shape.IsItem(stage) ? [given] : [given, Filled(Cs.Id(Array))];
            yield return Started(shape, stage, argument, slot, shared, tests, (array, Cs.Id(Array)));
        }

        if (ListAt(shape, stage) is { } list)
        {
            var type = Cs.Generic("global::System.Collections.Generic.List", element);
            var given = NodeFactory.Is(source, Cs.DeclarationPattern(type, Listed));
            var exact = Cs.Binary(
                CsOperator.Equal, Cs.Id(Listed).Member("GetType").Call(), NodeFactory.TypeOf(type));
            yield return Started(shape, stage, argument, slot, shared, [given, exact], (list, Cs.Id(Listed)));
        }

        yield return StandDown.Returned(shape, stage);
    }

    private static CsStatement Started(
        ChainShape shape,
        int stage,
        string argument,
        CsExpression slot,
        Func<CsExpression, CsExpression> shared,
        CsExpression[] tests,
        (int Link, CsExpression Side) handed)
    {
        CsExpression[] all = shape.Plan.Stages[stage].OperandRoot == RootKind.Array
            ? [.. tests, Filled(NodeFactory.Cast(shape.Delegate(stage), Cs.Id(argument)))]
            : tests;
        return Cs.If(
            all.Aggregate((before, test) => Cs.Binary(CsOperator.AndAlso, before, test)),
            Cs.Body(
            [
                .. EmptyStart.Starting(shape, stage, slot, shape.Plan.Root == RootKind.List ? handed.Side : null),
                .. Given(shape, handed.Link, handed.Side),
                Cs.Return(shared(EmptyStart.Holder(shape, stage - 1))),
            ]));
    }

    private static IEnumerable<CsStatement> Given(ChainShape shape, int link, CsExpression side) => link < 0
        ? []
        : [Cs.Statement(Cs.Assign(EmptyStart.Holder(shape, link).Member(shape.Field(link)), side))];

    public static CsStatement? Items(ChainShape shape, CsExpression source) =>
        shape.Plan.Root == RootKind.Array && Covers(shape)
            ? Cs.Local(Part(shape, 0), ChainShape.ItemsName, source)
            : null;

    public static CsType Operand(ChainShape shape, int link) =>
        shape.Plan.Stages[link].OperandRoot == RootKind.Array && Covers(shape)
            ? Part(shape, link)
            : shape.HeldType(link);

    public static CsExpression Whole(ChainShape shape, int position, bool array, CsExpression held) =>
        array && Covers(shape)
            ? Cs.Binary(CsOperator.Coalesce, held, EmptyArray.Of(shape.Element(position)))
            : NodeFactory.NullForgiving(held);

    public static CsExpression Replayed(ChainShape shape, int link, CsExpression holder, CsExpression called)
    {
        var after = Enumerable.Range(link + 1, shape.Plan.Stages.Length - link - 1);
        return shape.IsDelegate(link) && after.Any(stage => Applies(shape, stage))
            ? NodeFactory.Conditional(
                Cs.Binary(CsOperator.Equal, holder.Member(shape.Field(link)), Cs.Literal(null)),
                EmptyArray.Result(shape, link),
                called)
            : called;
    }

    private static CsType Part(ChainShape shape, int position) =>
        Cs.Generic("global::System.ReadOnlySpan", shape.Element(position));

    private static CsExpression Filled(CsExpression array) =>
        Cs.Binary(CsOperator.NotEqual, array.Member("Length"), Cs.Literal(0));

    private static int? ArrayAt(ChainShape shape, int stage)
    {
        var stages = shape.Plan.Stages;
        if (shape.Plan.Root == RootKind.List || stages.Take(stage).Any(IsList))
        {
            return null;
        }

        return IsConcat(stages[stage - 1]) ? stage - 1 : shape.IsItem(stage) ? Root : null;
    }

    private static int? ListAt(ChainShape shape, int stage)
    {
        var before = shape.Plan.Stages.Take(stage).ToList();
        var at = before.FindIndex(IsList);
        if (shape.Plan.Root == RootKind.List)
        {
            return at < 0 && before.All(IsConcat) ? Root : null;
        }

        return at >= 0 && before.Skip(at).All(IsConcat) && before.FindLastIndex(IsList) == at ? at : null;
    }

    private static bool IsList(Stage stage) => stage.OperandRoot == RootKind.List;

    private static bool Enumerates(Stage stage) => IsConcat(stage)
        ? stage.OperandRoot is RootKind.Array or RootKind.List
        : Plain(stage) && stage.Operator is OperatorKind.Where or OperatorKind.Select or OperatorKind.WhereIndexed
            or OperatorKind.SelectIndexed or OperatorKind.Append or OperatorKind.Prepend;

    private static bool IsConcat(Stage stage) => Plain(stage) && stage.Operator == OperatorKind.Concat;

    private static bool Plain(Stage stage) => stage is { Origin: null, Consumed: null, Viewed: false, Upcast: false };
}
