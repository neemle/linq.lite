using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A subclass of the collection may be an IList<T>, which the reference reads by its count and indexer: a second answer.
// Behind an interface the object may be an array or a list too, each read by its own loop.
internal static class RunTimeRoot
{
    private const string Origin = "origin";
    private const string Listed = "listed";
    private const string AsArray = "asArray";
    private const string AsList = "asList";

    public static bool Sorts(ChainPlan plan) => plan is { Collection.IsOpen: true, Stages.Length: > 0 }
        && plan.Stages[0].Operator == OperatorKind.Select;

    // An empty array answers with the empty array, and a private iterator selects for itself: both are System.Linq's.
    public static CsStatement Declined(ChainShape shape)
    {
        var source = Cs.Id(shape.SourceName(0));
        var iterator = NodeFactory.Is(source, Cs.DeclarationPattern(Wrapping.Of("IEnumerator", shape), "_"));
        return Cs.If(
            Cs.Binary(CsOperator.OrElse, iterator, ForeignOperand.Empty(shape, source, "bare")),
            Cs.Body(StandDown.Returned(shape, 0)));
    }

    public static CsStatement Held(ChainShape shape, CsExpression source) =>
        shape.Relisted is null && !shape.SortsAtRunTime
            ? DeadSkip.Source(shape, source)
            : Cs.Local(shape.Root, Origin, source);

    public static IEnumerable<CsStatement> Choosing(
        ChainShape shape,
        Func<ChainShape, IEnumerable<CsStatement>> answered)
    {
        if (shape.SortsAtRunTime)
        {
            return Sorted(shape, answered);
        }

        return shape.Relisted is { } relisted ? [Asked(shape, relisted, answered)] : answered(shape);
    }

    // Choosing ends the terminal and every answer returns, so the three bodies follow one another.
    private static IEnumerable<CsStatement> Sorted(
        ChainShape shape,
        Func<ChainShape, IEnumerable<CsStatement>> answered)
    {
        // Without its annotation: `is string?[] name` reads back as a conditional.
        var element = TypeText.RunTimeType(shape.ElementText(0));
        var list = Cs.Generic("global::System.Collections.Generic.List", element);
        yield return Found(shape.Sorted(RootKind.Array), TypeSpelling.ArrayOf(element), AsArray, answered);
        yield return Found(shape.Sorted(RootKind.List), list, AsList, answered);
        yield return shape.Relisted is { } relisted
            ? Asked(shape, relisted, answered)
            : Cs.Block([DeadSkip.Source(shape, Cs.Id(Origin)), .. answered(shape)]);
    }

    private static CsStatement Found(
        ChainShape kind,
        CsType sought,
        string name,
        Func<ChainShape, IEnumerable<CsStatement>> answered) => Cs.If(
            NodeFactory.Is(Cs.Id(Origin), Cs.DeclarationPattern(sought, name)),
            Cs.Body([DeadSkip.Source(kind, Cs.Id(name)), .. answered(kind)]));

    private static CsStatement Asked(
        ChainShape shape,
        ChainShape relisted,
        Func<ChainShape, IEnumerable<CsStatement>> answered)
    {
        var origin = Cs.Id(Origin);
        var derived = Cs.Binary(
            CsOperator.NotEqual,
            origin.Member("GetType").Call(),
            NodeFactory.TypeOf(shape.Root));
        var listed = NodeFactory.Is(origin, Cs.DeclarationPattern(relisted.Root, Listed));
        var asked = shape.Plan.Collection!.Walk == CollectionWalk.Interface
            ? listed
            : Cs.Binary(CsOperator.AndAlso, derived, listed);
        return Cs.If(
            asked,
            Cs.Body([DeadSkip.Source(relisted, Cs.Id(Listed)), .. answered(relisted)]),
            Cs.Block([DeadSkip.Source(shape, origin), .. answered(shape)]));
    }
}
