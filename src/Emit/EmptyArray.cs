using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// An empty array takes no carrier (LINQ-235 D7 19, 244, 552) unless a link has no shortcut; raised in place.
internal static class EmptyArray
{
    private const string Source = "source";

    private const string Emptied = "emptied";

    private static readonly HashSet<OperatorKind> Unshortened =
    [
        OperatorKind.Zip, OperatorKind.ZipSelector, OperatorKind.Zip3, OperatorKind.DefaultIfEmpty,
        OperatorKind.DefaultIfEmptyValue, OperatorKind.Except, OperatorKind.Intersect, OperatorKind.ExceptBy,
        OperatorKind.IntersectBy, OperatorKind.Union, OperatorKind.UnionBy, OperatorKind.Order,
        OperatorKind.OrderDescending, OperatorKind.OrderBy, OperatorKind.OrderByDescending, OperatorKind.ThenBy,
        OperatorKind.ThenByDescending, OperatorKind.RightJoin,
    ];

    public static bool OverArray(ChainShape shape) => Shortens(shape) && !JoinsTwice(shape.Plan);

    public static bool Shortens(ChainShape shape) => shape.Plan.Root == RootKind.Array && shape.FirstWrapper != 0
        && !shape.Plan.Stages.Any(stage => Unshortened.Contains(stage.Operator));

    private static bool JoinsTwice(ChainPlan plan) =>
        plan.Stages.Length <= ObjectLayout.SingleLimit
        && plan.Terminal.Kind is TerminalKind.ToList or TerminalKind.ToArray or TerminalKind.Count
        && plan.Stages.Count(stage => stage.Operator == OperatorKind.Concat) > 1
        && plan.Stages.All(stage => stage
            is { Origin: null, Operator: OperatorKind.Concat, OperandRoot: RootKind.Array }
            or
            {
                Origin: null, Operator: OperatorKind.Where or OperatorKind.Select,
                ArgumentKind: ArgumentKind.Delegate
            });

    public static bool Applies(ChainShape shape) =>
        OverArray(shape) || shape.HasCounts || shape.OverGenerated || TakesBehindAJoin(shape);

    private static bool TakesBehindAJoin(ChainShape? shape) => shape is not null
        && (shape.Plan.Stages.Any(stage => stage.Operator == OperatorKind.FannedTake)
            || TakesBehindAJoin(shape.Upstream));

    public static bool InInterceptor(ChainShape shape) => !shape.PerSite && Applies(shape);

    public static bool StaysIterator(ChainShape shape)
    {
        var stages = shape.Plan.Stages;
        var last = stages.Length - 1;
        while (last >= 0 && Passes(stages[last]))
        {
            last--;
        }

        return last >= 0 && MakesIterator(stages[last]);
    }

    public static bool MakesIterator(Stage stage) =>
        stage is { Origin: null, Operator: OperatorKind.Where or OperatorKind.Select };

    private static bool Passes(Stage stage) => stage is
    {
        Origin: null,
        Operator: OperatorKind.Skip or OperatorKind.SkipWhile or OperatorKind.SkipWhileIndexed
            or OperatorKind.TakeWhile or OperatorKind.TakeWhileIndexed or OperatorKind.WhereIndexed
            or OperatorKind.SelectIndexed,
    };

    public static CsExpression Result(ChainShape shape, int stage) =>
        Of(TypeText.Parse(shape.SignatureText(stage + 1)));

    public static CsExpression Of(CsType element) =>
        NodeFactory.Generic("global::System.Array", "Empty", element).Call();

    public static CsStatement Guard(ChainShape shape, int stage, CsExpression items) => Cs.If(
        Cs.Binary(CsOperator.Equal, items.Member("Length"), Cs.Literal(0)),
        Cs.Body(Cs.Return(Result(shape, stage))));

    public static CsStatement Passed(ChainShape shape, int stage, string argument, CsExpression carrier) =>
        Cs.If(
            Cs.Binary(CsOperator.Equal, carrier, Cs.Literal(null)),
            Cs.Body([.. PassedOn(shape, stage, argument)]));

    public static IEnumerable<CsStatement> PassedOn(ChainShape shape, int stage, string argument)
    {
        if (shape.IsDelegate(stage) || shape.Plan.Stages[stage].ArgumentKind == ArgumentKind.Operand)
        {
            yield return ArgumentChecks.Rejected(argument);
        }

        foreach (var name in shape.CheckedRest(stage))
        {
            yield return ArgumentChecks.Rejected(name);
        }

        if (shape.IsSize(stage))
        {
            yield return ArgumentChecks.BelowOne(argument);
        }

        yield return Cs.Return(OperatorTraits.Filters(shape.Plan.Stages[stage].Operator)
            ? Cs.Id(Source)
            : Result(shape, stage));
    }

    public static CsStatement Terminal(ChainShape shape, CsExpression carrier) =>
        Cs.If(Cs.Binary(CsOperator.Equal, carrier, Cs.Literal(null)), Cs.Body([.. Absent(shape)]));

    public static CsStatement[] Uncarried(ChainShape shape) => RaisesHere(shape)
        ? [.. Raised(shape), StandDown.Returned(shape)]
        : StandDown.Handed(shape);

    private static bool RaisesHere(ChainShape shape) => Applies(shape) && !shape.DefaultsAnEmptied
        && Failures.Throws(shape.Plan.Terminal.Kind)
        && Enumerable.Range(0, shape.Stages).Any(shape.MayCollapse);

    public static IEnumerable<CsStatement> OverNoOperands(ChainShape shape) => AnswersOverNoOperands(shape)
        ? Raised(shape, HandsAList(shape) ? NoList(shape) : null)
        : [];

    public static bool AnswersOverNoOperands(ChainShape shape) =>
        shape.LeavesAtTheLink && !shape.TakesReturned
        && (shape.Plan.Stages.Any(stage => stage.ArgumentKind == ArgumentKind.Sequence)
            || Enumerable.Range(0, shape.Stages).Any(shape.MayCollapse))
        && (TerminalForms.Raises(shape.Plan.Terminal.Kind)
            || shape.Plan.Terminal.Kind is TerminalKind.ElementAt or TerminalKind.AggregateSelector);

    private static bool HandsAList(ChainShape shape) => shape.Plan.Root == RootKind.List
        || shape.Plan.Stages.Any(stage => stage.OperandRoot == RootKind.List);

    private static CsExpression NoList(ChainShape shape)
    {
        var source = Cs.Id(Source);
        var element = TypeText.Parse(shape.SignatureText(shape.TerminalIndex));
        var list = Cs.Generic("global::System.Collections.Generic.List", element);
        var exact = Cs.Binary(
            CsOperator.AndAlso,
            Cs.Binary(CsOperator.NotEqual, source, Cs.Literal(null)),
            Cs.Binary(CsOperator.Equal, source.Member("GetType").Call(), NodeFactory.TypeOf(list)));
        var count = NodeFactory.Cast(list, source).Member("Count");
        return Cs.Binary(CsOperator.AndAlso, exact, Cs.Binary(CsOperator.Equal, count, Cs.Literal(0)));
    }

    private static IEnumerable<CsStatement> Raised(ChainShape shape, CsExpression? also = null)
    {
        var emptied = Cs.Id(Emptied);
        var array = Cs.Type("global::System.Array");
        yield return Cs.Local(Cs.Nullable(array), Emptied, NodeFactory.As(array, Cs.Id(Source)));
        var found = Cs.Binary(CsOperator.NotEqual, emptied, Cs.Literal(null));
        var none = Cs.Binary(CsOperator.Equal, emptied.Member("Length"), Cs.Literal(0));
        var nothing = Cs.Binary(CsOperator.AndAlso, found, none);
        yield return Cs.If(
            also is null ? nothing : Cs.Binary(CsOperator.OrElse, nothing, also),
            Cs.Body([.. Absent(shape)]));
    }

    public static IEnumerable<CsStatement> Absent(ChainShape shape) =>
        TerminalForms.Folds(shape.Plan.Terminal.Kind) ? FoldTerminal.Absent(shape)
        : TerminalForms.Reduces(shape.Plan.Terminal.Kind) ? ReducingTerminal.Absent(shape)
        : Answered(shape);

    private static IEnumerable<CsStatement> Answered(ChainShape shape)
    {
        var kind = shape.Plan.Terminal.Kind;
        if (kind == TerminalKind.SequenceEqual)
        {
            return
            [
                .. shape.CheckedArguments.Select(argument => ArgumentChecks.Rejected(argument.Name)),
                .. SequenceEqualTerminal.Absent(shape),
            ];
        }

        var raises = TerminalForms.Result(kind) == ResultForm.Element || TerminalForms.SpanRaise(kind);
        return
        [
            .. shape.CheckedArguments.Select(argument => ArgumentChecks.Rejected(argument.Name)),
            raises ? Failures.OverAnEmptyArray(shape) : Answer(shape),
        ];
    }

    public static CsStatement Answer(ChainShape shape) => TerminalForms.Result(shape.Plan.Terminal.Kind) switch
    {
        ResultForm.Array => Cs.Return(shape.Plan.Terminal.Viewed
            ? NodeFactory.Generic("global::System.Array", "Empty", shape.ReadElement).Call()
            : Result(shape, shape.TerminalIndex - 1)),
        ResultForm.Set or ResultForm.Dictionary => Cs.Return(NodeFactory.New(
            TypeText.Parse(shape.Plan.Terminal.ResultType), ToHashSetTerminal.Comparers(shape))),
        ResultForm.List => Cs.Return(NodeFactory.New(TypeText.Parse(shape.Plan.Terminal.ResultType))),
        ResultForm.Bool => Cs.Return(Cs.Literal(shape.Plan.Terminal.Kind == TerminalKind.AllPredicate)),
        ResultForm.ElementOrDefault => TerminalForms.Fallback(shape.Plan.Terminal) is null
            ? Nothing.Answered(shape.Signature)
            : Cs.Return(TerminalExit.Defaulted(shape)),
        _ => Cs.Return(Cs.Literal(0)),
    };
}
