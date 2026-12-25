using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// An empty array takes no carrier (LINQ-235 D7 19, LINQ-244), unless a link of the chain has no such shortcut.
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
        OperatorKind.ThenByDescending,
    ];

    public static bool OverArray(ChainShape shape) => shape.Plan.Root == RootKind.Array && shape.FirstWrapper != 0
        && !shape.Plan.Stages.Any(stage => Unshortened.Contains(stage.Operator));

    public static bool Applies(ChainShape shape) => OverArray(shape) || shape.HasCounts || shape.OverGenerated;

    public static bool InInterceptor(ChainShape shape) => !shape.PerSite && Applies(shape);

    // Under the size-optimised System.Linq a Where or a Select makes an iterator of an empty array, not an empty array.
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

    // These links leave an iterator an iterator; after any other one the chain keeps the empty array's text.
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

    private static bool RaisesHere(ChainShape shape) => Applies(shape)
        && Failures.Throws(shape.Plan.Terminal.Kind)
        && Enumerable.Range(0, shape.Stages).Any(shape.MayCollapse);

    private static IEnumerable<CsStatement> Raised(ChainShape shape)
    {
        var emptied = Cs.Id(Emptied);
        yield return Cs.Var(Emptied, NodeFactory.As(Cs.Type("global::System.Array"), Cs.Id(Source)));
        var found = Cs.Binary(CsOperator.NotEqual, emptied, Cs.Literal(null));
        var none = Cs.Binary(CsOperator.Equal, emptied.Member("Length"), Cs.Literal(0));
        yield return Cs.If(Cs.Binary(CsOperator.AndAlso, found, none), Cs.Body([.. Absent(shape)]));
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

    private static CsStatement Answer(ChainShape shape) => TerminalForms.Result(shape.Plan.Terminal.Kind) switch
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
