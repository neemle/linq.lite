using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// System.Linq reads a List<T> subclass or an empty array operand of Concat otherwise: such a chain leaves here.
internal static class ForeignList
{
    private const string Enumerable = "global::System.Linq.Enumerable";

    private const string Collection = "global::System.Collections.Generic.ICollection";

    private const string Counted = "count";

    private const string Indexed = "global::System.Collections.Generic.IList";

    private const int CheckedCountMajor = 11;

    public static IEnumerable<CsStatement> Link(ChainShape shape, int stage, string argument)
    {
        var source = Cs.Id(shape.SourceName(stage));
        var other = Cs.Id(argument);
        var tests = new List<CsExpression>();
        if (shape.Plan.Root == RootKind.List)
        {
            tests.Add(Foreign(source, shape.Root));
        }

        if (shape.Plan.Stages[stage].OperandRoot == RootKind.List)
        {
            tests.Add(Foreign(other, shape.Delegate(stage)));
        }

        if (shape.IsSequence(stage) && !EmptyOperand.Walked(shape, stage))
        {
            tests.AddRange(EmptyOperands(shape, stage, source, other));
        }

        if (shape.IsGeneratedOperand(stage))
        {
            tests.Add(Cs.Binary(CsOperator.Equal, source, Cs.Literal(null)));
        }

        if (tests.Count == 0)
        {
            yield break;
        }

        var passed = shape.IsSequence(stage)
            ? [NodeFactory.NullForgiving(source), NodeFactory.NullForgiving(other)]
            : new CsExpression[] { source, other };
        var handed = Counts(shape) ? source : Handed(shape, stage, passed);
        var foreign = tests.Aggregate((any, one) => Cs.Binary(CsOperator.OrElse, any, one));
        yield return Cs.If(
            foreign,
            Cs.Body(
            [
                .. OperandBuilder.Unwrapped(shape, stage, argument),
                .. Refused(shape, stage, argument),
                Cs.Return(handed),
            ]));
    }

    // Size-optimised code the terminal hands on reads System.Linq's sequence: the twin's carrier is not one.
    private static CsExpression Handed(ChainShape shape, int stage, CsExpression[] passed)
    {
        var linq = Linq(OperatorTraits.Method(shape.Plan.Stages[stage].Operator)).Call(passed);
        if (shape.Twin is not { } twin)
        {
            return linq;
        }

        var walked = twin.Link.Call(passed);
        return shape.SizeOptimised.Guarded ? NodeFactory.Conditional(StandDown.On, linq, walked) : walked;
    }

    private static CsStatement[] Refused(ChainShape shape, int stage, string argument) =>
        shape.IsDelegate(stage) ? [ArgumentChecks.Rejected(argument)]
        : shape.IsSequence(stage)
        ? [ArgumentChecks.Rejected(shape.SourceName(stage)), ArgumentChecks.Rejected(argument)]
        : [];

    public static CsStatement[] Later(ChainShape shape, int stage) => Counts(shape)
        ? [Cs.Return(Cs.Id(shape.SourceName(stage)))]
        : StandDown.Handed(shape, stage);

    private static IEnumerable<CsExpression> EmptyOperands(
        ChainShape shape,
        int stage,
        CsExpression first,
        CsExpression second)
    {
        if (shape.Plan.Root == RootKind.Array)
        {
            yield return Empty(first, shape.Root);
        }
        else if (shape.Plan.Collection is { IsOpen: true })
        {
            yield return ForeignOperand.Empty(shape, first, "bare");
        }

        if (shape.Plan.Stages[stage].OperandRoot == RootKind.Array)
        {
            if (!EmptyOperand.Chooses(shape, stage))
            {
                yield return Empty(second, shape.Delegate(stage));
            }
        }
        else if (shape.Plan.Stages[stage].OperandRoot == RootKind.Collection)
        {
            yield return ForeignOperand.Empty(shape, second);
        }

        if (shape.IsGeneratedOperand(stage))
        {
            yield return Cs.Binary(
                CsOperator.AndAlso,
                Cs.Binary(CsOperator.NotEqual, second, Cs.Literal(null)),
                OperandBuilder.Absent(shape, stage, second));
        }
    }

    public static CsStatement IndexedFirst(ChainShape shape)
    {
        var source = Cs.Id(shape.SourceName(0));
        var foreign = shape.Plan.ThroughSequence
            ? Cs.Binary(
                CsOperator.NotEqual,
                NodeFactory.As(Cs.Generic(Collection, shape.Element(0)), source),
                Cs.Literal(null))
            : Cs.Binary(CsOperator.NotEqual, source.Member("GetType").Call(), NodeFactory.TypeOf(shape.Root));
        return Cs.If(foreign, Cs.Body(StandDown.Returned(shape, 0)));
    }

    public static CsExpression Uncarried(ChainShape shape, int stage) =>
        stage > 0 ? NotOf(StageBuilder.InputType(shape, stage), Cs.Id(shape.SourceName(stage)))
        : shape.Plan.Root == RootKind.Collection ? Indexable(shape)
        : shape.Plan.Root == RootKind.Array ? Emptied(Cs.Id(shape.SourceName(0)))
        : Foreign(Cs.Id(shape.SourceName(0)), shape.Root);

    private static CsExpression Emptied(CsExpression source) => Cs.Binary(
        CsOperator.AndAlso,
        NodeFactory.Is(source, Cs.DeclarationPattern(Cs.Type("global::System.Array"), "emptied")),
        Cs.Binary(CsOperator.Equal, Cs.Id("emptied").Member("Length"), Cs.Literal(0)));

    private static CsExpression Indexable(ChainShape shape) => Cs.Binary(
        CsOperator.NotEqual,
        NodeFactory.As(Cs.Generic(Indexed, shape.Element(0)), Cs.Id(shape.SourceName(0))),
        Cs.Literal(null));

    public static CsExpression NotOf(CsType carrier, CsExpression source) =>
        Cs.Binary(CsOperator.Equal, NodeFactory.As(carrier, source), Cs.Literal(null));

    public static CsStatement[] Carried(
        CsExpression source,
        CsType carrier,
        string name,
        params CsStatement[] otherwise) =>
    [
        Cs.Local(Cs.Nullable(carrier), name, NodeFactory.As(carrier, source)),
        Cs.If(Cs.Binary(CsOperator.Equal, Cs.Id(name), Cs.Literal(null)), Cs.Body(otherwise)),
    ];

    public static CsStatement[] Terminal(ChainShape shape, CsExpression source)
    {
        var held = NodeFactory.NullForgiving(source);
        if (Counts(shape))
        {
            return OneMore(shape, held);
        }

        return
        [
            .. EmptyArray.OverNoOperands(shape),
            .. shape.CheckedArguments.Select(argument => ArgumentChecks.Rejected(argument.Name)),
            .. HandedTerminal.Answered(shape, source),
            .. LengthOfTheSideLeft(shape, source),
            .. shape.Twin is { } twin ? [twin.Answered(shape, source)] : Array.Empty<CsStatement>(),
            Cs.Return(shape.Plan.Terminal.Arguments.Length > 0
                ? StandDown.Called(shape, held)
                : Linq(TerminalForms.Method(shape.Plan.Terminal.Kind)).Call(held)),
        ];
    }

    private static IEnumerable<CsStatement> LengthOfTheSideLeft(ChainShape shape, CsExpression source)
    {
        var element = shape.SignatureText(shape.TerminalIndex);
        if (shape.Plan.Terminal.Kind != TerminalKind.Count || shape.Plan.Root != RootKind.Array
            || element.EndsWith(']') || !shape.Plan.Stages.All(stage =>
                stage is { Operator: OperatorKind.Concat, OperandRoot: RootKind.Array }))
        {
            yield break;
        }

        var left = NodeFactory.Is(source, Cs.DeclarationPattern(SideLeft(element), "left"));
        yield return Cs.If(left, Cs.Body(Cs.Return(Cs.Id("left").Member("Length"))));
    }

    private static CsType SideLeft(string element) =>
        element.StartsWith('(') || (element.EndsWith('?') && ValueTypes.Known(element) != true)
            ? Cs.Type("global::System.Array")
            : TypeText.Parse(element + "[]");

    private static CsStatement[] OneMore(ChainShape shape, CsExpression held)
    {
        var element = TypeText.Parse(shape.SignatureText(shape.TerminalIndex));
        var count = Cs.Id(Counted);
        var items = shape.Plan.Stages.Length;
        var sum = Cs.Binary(CsOperator.Add, count, Cs.Literal(items));
        var wrapped = NodeFactory.Conditional(
            Wraps(count, items), NodeFactory.Unchecked(sum), NodeFactory.Checked(sum));
        return
        [
            NodeFactory.Int(Counted, NodeFactory.Cast(Cs.Generic(Collection, element), held).Member("Count")),
            Cs.Return(ChecksItemCounts(shape) ? NodeFactory.Checked(sum) : wrapped),
        ];
    }

    private static CsExpression Wraps(CsExpression count, int items)
    {
        var fits = items == 1
            ? Cs.Binary(CsOperator.NotEqual, count, Cs.Literal(int.MaxValue))
            : Cs.Binary(CsOperator.LessThanOrEqual, count, Cs.Literal(int.MaxValue - items));
        return Cs.Binary(
            CsOperator.OrElse, fits, Cs.Binary(CsOperator.LessThan, RunningMajor, Cs.Literal(CheckedCountMajor)));
    }

    public static CsExpression RunningMajor =>
        NodeFactory.TypeReference(Cs.Type("global::System.Environment")).Member("Version").Member("Major");

    public static bool ChecksItemCounts(ChainShape shape) => shape.Plan.Terminal.LinqMajor >= CheckedCountMajor;

    public static bool Counts(ChainShape shape) => shape.Emission == TerminalEmission.WrappedCount
        && !shape.Plan.JoinsAWiderList
        && shape.Plan.Stages.All(stage => stage.ArgumentKind != ArgumentKind.Sequence);

    public static CsExpression Linq(string method) =>
        NodeFactory.TypeReference(Cs.Type(Enumerable)).Member(method);

    private static CsExpression Empty(CsExpression value, CsType array) => Cs.Binary(
        CsOperator.AndAlso,
        Cs.Binary(CsOperator.NotEqual, value, Cs.Literal(null)),
        Cs.Binary(CsOperator.Equal, NodeFactory.Cast(array, value).Member("Length"), Cs.Literal(0)));

    private static CsExpression Foreign(CsExpression value, CsType exact) => Cs.Binary(
        CsOperator.AndAlso,
        Cs.Binary(CsOperator.NotEqual, value, Cs.Literal(null)),
        Cs.Binary(CsOperator.NotEqual, value.Member("GetType").Call(), NodeFactory.TypeOf(exact)));
}
