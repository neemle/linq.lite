using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class DeadSkip
{
    public const string Root = "root";

    public static CsStatement Source(ChainShape shape, CsExpression source) =>
        KeepsRoot(shape) ? Cs.Local(shape.Root, Root, source) : Items(shape, source);

    public static CsExpression Length(ChainShape shape) => Held(shape).Member("Length");

    public static CsExpression Held(ChainShape shape) =>
        Cs.Id(KeepsRoot(shape) ? Root : ChainShape.ItemsName);

    public static CsExpression RootLength(ChainShape shape) => KeepsRoot(shape)
        ? Cs.Id(Root).Member(shape.Plan.Root == RootKind.Array ? "Length" : "Count")
        : WrappedTerminal.Length(shape);

    public static IEnumerable<CsStatement> Choosing(
        ChainShape shape,
        Func<ChainShape, IEnumerable<CsStatement>> answered)
    {
        var tree = shape.DeadSkips;
        return tree.Splits ? [Chosen(shape, tree, [], answered)]
            : HoldsRoot(shape) ? [Items(shape, Cs.Id(Root)), .. answered(shape)]
            : answered(shape);
    }

    private static bool HoldsRoot(ChainShape shape) =>
        shape.RangeLinks.Count > 0 || (!shape.Compact && shape.DeadSkips.Splits);

    private static CsStatement Chosen(
        ChainShape shape,
        SkipTree node,
        IReadOnlyList<int> dropped,
        Func<ChainShape, IEnumerable<CsStatement>> answered) => Cs.If(
        Dead(shape, node.Run),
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

        var leaf = dropped.Count == 0 ? shape : SkippedWrapper.Trimmed(shape.Without(dropped));
        return leaf.KeepsRoot ? [.. answered(leaf)] : [Items(leaf, Cs.Id(Root)), .. answered(leaf)];
    }

    private static CsExpression Dead(ChainShape shape, IReadOnlyList<int> run)
    {
        if (shape.Groups.FirstOrDefault(group => group.Links.SequenceEqual(run)) is { } whole)
        {
            var lower = Cs.Id(whole.Named(SkipTakeBounds.Lower));
            return Cs.Binary(CsOperator.Equal, lower, Cs.Literal(0));
        }

        return run
            .Select(link => (CsExpression)Cs.Binary(
                CsOperator.LessThanOrEqual, Cs.Id(shape.Local(link)), Cs.Literal(0)))
            .Aggregate((all, one) => Cs.Binary(CsOperator.AndAlso, all, one));
    }

    private static bool KeepsRoot(ChainShape shape) => shape.KeepsRoot || HoldsRoot(shape);

    public static CsStatement Items(ChainShape shape, CsExpression source) =>
        shape.IteratesSpan && !shape.WalksWindow
            ? Cs.Var(ChainShape.ItemsName, ToListNames.Marshal("AsSpan").Call(source))
            : Cs.Local(shape.Items, ChainShape.ItemsName, source);
}
