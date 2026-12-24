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
        IEnumerable<CsStatement> folded,
        IEnumerable<CsStatement> answered,
        Func<ChainShape, IEnumerable<CsStatement>> looped)
    {
        if (!shape.MayDropEverySkip)
        {
            return folded.Concat(answered);
        }

        var bare = shape.Unpartitioned();
        var none = Cs.Binary(CsOperator.Equal, Cs.Id(SkipTakeBounds.Lower), Cs.Literal(0));
        var held = Cs.Id(Root);
        return folded.Append(Cs.If(
            none,
            Cs.Body([Items(bare, held), .. looped(bare)]),
            Cs.Block([Items(shape, held), .. answered])));
    }

    private static CsStatement Items(ChainShape shape, CsExpression source) =>
        shape.IteratesSpan && !shape.WalksWindow
            ? Cs.Var(ChainShape.ItemsName, ToListNames.Marshal("AsSpan").Call(source))
            : Cs.Local(shape.Items, ChainShape.ItemsName, source);
}
