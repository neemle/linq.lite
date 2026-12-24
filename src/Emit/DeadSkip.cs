using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class DeadSkip
{
    private const string Root = "root";

    public static CsStatement Source(ChainShape shape, CsExpression source) =>
        shape.DeadSkips.Splits ? Cs.Local(shape.Root, Root, source) : Items(shape, source);

    public static CsExpression Held(ChainShape shape) =>
        Cs.Id(shape.DeadSkips.Splits ? Root : ChainShape.ItemsName);

    public static IEnumerable<CsStatement> Choosing(
        ChainShape shape,
        Func<ChainShape, IEnumerable<CsStatement>> answered)
    {
        var tree = shape.DeadSkips;
        return tree.Splits ? [Chosen(shape, tree, [], answered)] : answered(shape);
    }

    public static IEnumerable<ChainShape> Leaves(ChainShape shape) => Leaves(shape, shape.DeadSkips, []);

    private static IEnumerable<ChainShape> Leaves(ChainShape shape, SkipTree tree, IReadOnlyList<int> dropped) =>
        tree.Splits
            ? Leaves(shape, tree.Dead!, [.. dropped, .. tree.Run]).Concat(Leaves(shape, tree.Live!, dropped))
            : [dropped.Count == 0 ? shape : shape.Without(dropped)];

    private static CsStatement Chosen(
        ChainShape shape,
        SkipTree node,
        IReadOnlyList<int> dropped,
        Func<ChainShape, IEnumerable<CsStatement>> answered) => Cs.If(
        CountState.Dead(shape, node.Run),
        Cs.Body(Arm(shape, node.Dead!, [.. dropped, .. node.Run], answered)),
        Cs.Block(Arm(shape, node.Live!, dropped, answered)));

    private static CsStatement[] Arm(
        ChainShape shape,
        SkipTree tree,
        IReadOnlyList<int> dropped,
        Func<ChainShape, IEnumerable<CsStatement>> answered)
    {
        if (tree.Splits)
        {
            return [Chosen(shape, tree, dropped, answered)];
        }

        var leaf = dropped.Count == 0 ? shape : shape.Without(dropped);
        return [Items(leaf, Cs.Id(Root)), .. answered(leaf)];
    }

    private static CsStatement Items(ChainShape shape, CsExpression source) =>
        shape.IteratesSpan && !shape.WalksWindow
            ? Cs.Var(ChainShape.ItemsName, ToListNames.Marshal("AsSpan").Call(source))
            : Cs.Local(shape.Items, ChainShape.ItemsName, source);
}
