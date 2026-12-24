using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Every partition link is a Skip that a count can make no link at all: the terminal picks the body outside the loop.
internal static class DeadSkip
{
    private const string Root = "root";

    public static CsStatement Source(ChainShape shape, CsExpression source) =>
        shape.MayDropEverySkip ? Cs.Local(shape.Root, Root, source) : Items(shape, source);

    public static IEnumerable<CsStatement> Choosing(
        ChainShape shape,
        Func<ChainShape, IEnumerable<CsStatement>> answered)
    {
        if (!shape.MayDropEverySkip)
        {
            return answered(shape);
        }

        var bare = shape.Without(shape.Groups.SelectMany(group => group.Links));
        var none = Cs.Binary(CsOperator.Equal, Cs.Id(SkipTakeBounds.Lower), Cs.Literal(0));
        var held = Cs.Id(Root);
        return
        [
            Cs.If(
                none,
                Cs.Body([Items(bare, held), .. answered(bare)]),
                Cs.Block([Items(shape, held), .. answered(shape)])),
        ];
    }

    private static CsStatement Items(ChainShape shape, CsExpression source) =>
        shape.IteratesSpan && !shape.WalksWindow
            ? Cs.Var(ChainShape.ItemsName, ToListNames.Marshal("AsSpan").Call(source))
            : Cs.Local(shape.Items, ChainShape.ItemsName, source);
}
