using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A subclass of the collection may be an IList<T>, which the reference reads by its count and indexer: a second answer.
internal static class RunTimeRoot
{
    private const string Origin = "origin";
    private const string Listed = "listed";

    public static CsStatement Held(ChainShape shape, CsExpression source) => shape.Relisted is null
        ? DeadSkip.Source(shape, source)
        : Cs.Local(shape.Root, Origin, source);

    public static IEnumerable<CsStatement> Choosing(
        ChainShape shape,
        Func<ChainShape, IEnumerable<CsStatement>> answered)
    {
        if (shape.Relisted is not { } relisted)
        {
            return answered(shape);
        }

        var origin = Cs.Id(Origin);
        var derived = Cs.Binary(
            CsOperator.NotEqual,
            origin.Member("GetType").Call(),
            NodeFactory.TypeOf(shape.Root));
        if (shape.WrapsAList)
        {
            return
            [
                Cs.If(
                    derived,
                    Cs.Body([DeadSkip.Source(relisted, origin), .. answered(relisted)]),
                    Cs.Block([DeadSkip.Source(shape, origin), .. answered(shape)])),
            ];
        }

        var listed = NodeFactory.Is(origin, Cs.DeclarationPattern(relisted.Root, Listed));
        var asked = shape.Plan.Collection!.Walk == CollectionWalk.Interface
            ? listed
            : Cs.Binary(CsOperator.AndAlso, derived, listed);
        return
        [
            Cs.If(
                asked,
                Cs.Body([DeadSkip.Source(relisted, Cs.Id(Listed)), .. answered(relisted)]),
                Cs.Block([DeadSkip.Source(shape, origin), .. answered(shape)])),
        ];
    }
}
